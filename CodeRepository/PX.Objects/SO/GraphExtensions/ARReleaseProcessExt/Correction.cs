using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM;

using ARRegisterAlias = PX.Objects.AR.Standalone.ARRegisterAlias;

namespace PX.Objects.SO.GraphExtensions.ARReleaseProcessExt
{
	public class Correction : PXGraphExtension<IN.GraphExtensions.ARReleaseProcessExt.ProcessInventory, ARReleaseProcess>
	{
		/// Overrides <seealso cref="ARReleaseProcess.CloseInvoiceAndClearBalances(ARRegister)"/>
		[PXOverride]
		public void CloseInvoiceAndClearBalances(ARRegister ardoc,
			Action<ARRegister> base_CloseInvoiceAndClearBalances)
		{
			if (ardoc.IsUnderCorrection == true && Base.IsIntegrityCheck == false)
			{
				MarkInvoiceCanceled((ARInvoice)ardoc);
			}

			base_CloseInvoiceAndClearBalances(ardoc);
		}

		/// Overrides <seealso cref="ARReleaseProcess.OpenInvoiceAndRecoverBalances(ARRegister)"/>
		[PXOverride]
		public void OpenInvoiceAndRecoverBalances(ARRegister ardoc,
			Action<ARRegister> base_OpenInvoiceAndRecoverBalances)
		{
			if (ardoc.IsUnderCorrection == true && !Base.IsIntegrityCheck)
			{
				throw new PXException(Messages.OnlyCancelCreditMemoCanBeApplied, ardoc.RefNbr);
			}

			base_OpenInvoiceAndRecoverBalances(ardoc);
		}

		/// Overrides <seealso cref="IN.GraphExtensions.ARReleaseProcessExt.ProcessInventory.ProcessARTranInventory(ARTran, ARInvoice, JournalEntry)"/>
		[PXOverride]
		public void ProcessARTranInventory(ARTran n, ARInvoice ardoc, JournalEntry je,
			Action<ARTran, ARInvoice, JournalEntry> base_ProcessARTranInventory)
		{
			if (ardoc.IsCancellation == true)
			{
				if (Base.IsIntegrityCheck || n?.LineType == SOLineType.Discount)
					return;

				foreach (INTran intran in Base1.GetINTransBoundToARTran(n))
				{
					intran.ARDocType = null;
					intran.ARRefNbr = null;
					intran.ARLineNbr = null;

					Base1.intranselect.Cache.MarkUpdated(intran, assertError: true);

					Base1.PostShippedNotInvoiced(intran, n, ardoc, je);
				}

				if (n.OrigInvoiceType != null)
				{
					var origARTran = ARTran.PK.Find(Base, n.OrigInvoiceType, n.OrigInvoiceNbr, n.OrigInvoiceLineNbr, PKFindOptions.IncludeDirty);
					if (origARTran?.InvtReleased == true)
					{
						origARTran.InvtReleased = false;
						Base.ARTran_TranType_RefNbr.Cache.MarkUpdated(origARTran);
					}
				}
			}
			else
			{
				base_ProcessARTranInventory(n, ardoc, je);
			}
		}

		public delegate List<ARRegister> ReleaseInvoiceDelegate(
			JournalEntry je,
			ARRegister doc,
			PXResult<ARInvoice, CurrencyInfo, Terms, Customer, Account> res,
			List<PMRegister> pmDocs);

		/// Overrides <seealso cref="ARReleaseProcess.ReleaseInvoice(JournalEntry, ARRegister, PXResult{ARInvoice, CurrencyInfo, Terms, Customer, Account}, List{PMRegister})"/>
		[PXOverride]
		public List<ARRegister> ReleaseInvoice(
			JournalEntry je,
			ARRegister doc,
			PXResult<ARInvoice, CurrencyInfo, Terms, Customer, Account> res,
			List<PMRegister> pmDocs,
			ReleaseInvoiceDelegate base_ReleaseInvoice) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			EnsureCanReleaseOrThrow(doc);

			// special handling for zero invoice correction
			ARInvoice ardoc = res;
			bool zeroCancellationInv = (ardoc.IsCancellation == true
				&& ardoc.CuryOrigDocAmt == 0m
				&& !string.IsNullOrEmpty(ardoc.OrigRefNbr));

			var ret = base_ReleaseInvoice(je, doc, res, pmDocs);

			if (zeroCancellationInv)
			{
				ARInvoice origInvoice = PXSelect<ARInvoice,
					Where<ARInvoice.docType, Equal<Required<ARInvoice.docType>>,
						And<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>>>>
					.Select(Base, ardoc.OrigDocType, ardoc.OrigRefNbr);

				if (origInvoice?.IsUnderCorrection == true && origInvoice.Canceled == false)
				{
					MarkInvoiceCanceled(origInvoice);
				}
			}

			return ret;
		}

		protected virtual void MarkInvoiceCanceled(ARInvoice arInvoice)
		{
			arInvoice.Canceled = true;

			ARInvoice.Events
				.Select(ev => ev.CancelDocument)
				.FireOn(Base, arInvoice);

			Base.ARDocument.Update(arInvoice);

			foreach (ARTran arTran in PXSelect<ARTran,
				Where<ARTran.tranType, Equal<Required<ARTran.tranType>>,
					And<ARTran.refNbr, Equal<Required<ARTran.refNbr>>,
					And<ARTran.canceled, Equal<False>>>>>
				.Select(Base, arInvoice.DocType, arInvoice.RefNbr))
			{
				arTran.Canceled = true;
				Base.Caches<ARTran>().Update(arTran);
			}
		}

		protected virtual void EnsureCanReleaseOrThrow(ARRegister doc)
		{
			if (doc.DocType == ARDocType.CreditMemo && doc.IsCancellation != true)
			{
				ARAdjust2 cancellationAdjust = SelectFrom<ARAdjust2>.
					InnerJoin<ARAdjust>.
					On<ARAdjust.adjdRefNbr.IsEqual<ARAdjust2.adjdRefNbr>.
						And<ARAdjust.adjdDocType.IsEqual<ARAdjust2.adjdDocType>>>.
					InnerJoin<ARRegister>.
					On<ARRegister.refNbr.IsEqual<ARAdjust2.adjgRefNbr>.
						And<ARRegister.docType.IsEqual<ARAdjust2.adjgDocType>>>.
					Where<ARAdjust.adjgDocType.IsEqual<ARRegister.docType.FromCurrent>.
						And<ARAdjust.adjgRefNbr.IsEqual<ARRegister.refNbr.FromCurrent>>.
						And<ARAdjust.voided.IsNotEqual<True>>.
						And<ARAdjust2.adjgRefNbr.IsNotEqual<ARRegister.refNbr.FromCurrent>.
							Or<ARAdjust2.adjgDocType.IsNotEqual<ARRegister.docType.FromCurrent>>>.
						And<ARAdjust2.voided.IsNotEqual<True>>.
						And<ARRegister.docType.IsEqual<ARDocType.creditMemo>>.
						And<ARRegister.isCancellation.IsEqual<True>>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { doc });

				if (cancellationAdjust != null)
				{
					throw new PXException(Messages.CantCreateApplicationToInvoiceUnderCorrection, cancellationAdjust.AdjdRefNbr);
				}
			}
			else if (doc.IsCancellation == true && doc.OrigRefNbr != null && doc.OrigDocType != null)
			{
				var arAdjustGroups = SelectFrom<ARAdjust>.
										Where<ARAdjust.adjdDocType.IsEqual<ARRegister.origDocType.FromCurrent>.
											And<ARAdjust.adjdRefNbr.IsEqual<ARRegister.origRefNbr.FromCurrent>>.
											And<ARAdjust.adjgDocType.IsNotEqual<ARRegister.docType.FromCurrent>.
												Or<ARAdjust.adjgRefNbr.IsNotEqual<ARRegister.refNbr.FromCurrent>>>.
											And<ARAdjust.voided.IsNotEqual<True>>>.
										Aggregate<To<GroupBy<ARAdjust.adjgDocType>,
											GroupBy<ARAdjust.adjgRefNbr>,
											GroupBy<ARAdjust.released>,
											Sum<ARAdjust.curyAdjdAmt>>>
										.View.ReadOnly.SelectMultiBound(Base, new[] { doc })
										.RowCast<ARAdjust>().ToList();

				if (arAdjustGroups.Any(a => a.Released == false))
				{
					throw new PXException(Messages.CantCancelInvoiceWithUnreleasedApplications);
				}

				var nonReversedCreditMemo = arAdjustGroups.FirstOrDefault(a => a.CuryAdjdAmt != 0m && a.AdjgDocType == ARDocType.CreditMemo);
				if (nonReversedCreditMemo != null)
				{
					throw new PXException(Messages.CantCancelInvoiceWithCM, nonReversedCreditMemo.AdjdRefNbr, nonReversedCreditMemo.AdjgRefNbr);
				}

				var nonReversedApplication = arAdjustGroups.FirstOrDefault(a => a.CuryAdjdAmt != 0m);
				if (nonReversedApplication != null)
				{
					throw new PXException(Messages.CantCancelInvoiceWithPayment, nonReversedApplication.AdjdRefNbr, nonReversedApplication.AdjgRefNbr);
				}

				(var origInvoice, var correction) = ReadOriginalInvoiceAndCorrectionNbr(doc.OrigDocType, doc.OrigRefNbr);
				if (origInvoice.CuryOrigDocAmt != doc.CuryOrigDocAmt)
				{
					if (origInvoice.IsTaxSaved != doc.IsTaxSaved)
						throw new PXException(Messages.CantCancelWhenExternalTaxFlagDiffers, doc.OrigRefNbr);
					else if (correction.RefNbr != null)
						throw new PXException(Messages.CantCorrectWhenCancellationAmountDiffers, doc.OrigRefNbr);
					else
						throw new PXException(Messages.CantCancelWhenCancelationAmountDiffers, doc.RefNbr, doc.OrigRefNbr);
				}

				var arAdjust = (ARAdjust) SelectFrom<ARAdjust>.
					Where<ARAdjust.adjdDocType.IsEqual<P.AsString.ASCII>.
						And<ARAdjust.adjdRefNbr.IsEqual<P.AsString>.
						And<ARAdjust.adjgDocType.IsEqual<P.AsString.ASCII>.
						And<ARAdjust.adjgRefNbr.IsEqual<P.AsString>>>>>
					.View.ReadOnly.SelectSingleBound(Base, null, origInvoice.DocType, origInvoice.RefNbr, doc.DocType, doc.RefNbr);

				if (origInvoice.CuryDocBal != origInvoice.CuryOrigDocAmt || (arAdjust?.CuryAdjdAmt ?? 0m) != origInvoice.CuryOrigDocAmt)
				{
					throw new PXException(Messages.CantCancelWhenBalanceInconsistent, doc.RefNbr);
				}
			}
		}

		protected virtual (ARInvoice, ARRegisterAlias) ReadOriginalInvoiceAndCorrectionNbr(string origDocType, string origRefNbr)
		{
			PXView view = new SelectFrom<ARInvoice>
				.LeftJoin<ARRegisterAlias>
					.On<ARRegisterAlias.origDocType.IsEqual<ARInvoice.docType>
					.And<ARRegisterAlias.origRefNbr.IsEqual<ARInvoice.refNbr>>
					.And<ARRegisterAlias.isCorrection.IsEqual<True>>>
				.Where<ARInvoice.docType.IsEqual<@P.AsString.ASCII>
					.And<ARInvoice.refNbr.IsEqual<@P.AsString>>
					.And<ARInvoice.isUnderCorrection.IsEqual<True>>>
				.View.ReadOnly(Base).View;

			using (new PXFieldScope(view,
				typeof(ARInvoice),
				typeof(ARRegisterAlias.docType),
				typeof(ARRegisterAlias.refNbr)))
			{
				var rec = (PXResult<ARInvoice>)view.SelectSingleBound(Array.Empty<object>(), origDocType, origRefNbr);
				return (rec, rec.GetItem<ARRegisterAlias>());
			}
		}
	}
}
