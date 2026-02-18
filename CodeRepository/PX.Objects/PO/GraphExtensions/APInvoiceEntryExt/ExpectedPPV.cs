using System;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CS;

using Amount = PX.Objects.AR.ARReleaseProcess.Amount;

namespace PX.Objects.PO.GraphExtensions.APInvoiceEntryExt
{
	public class ExpectedPPV : BaseUpdatePOAccrual<APInvoiceEntry.MultiCurrency, APInvoiceEntry, APInvoice>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.inventory>();

		#region ResetPPVValid

		protected virtual void _(Events.RowInserted<APTax> e) => ResetPPVValid(e.Row?.TaxID != null);
		protected virtual void _(Events.RowDeleted<APTax> e) => ResetPPVValid();
		protected virtual void _(Events.RowUpdated<APTax> e)
		{
			bool isPPVValid = e.Cache.ObjectsEqual<APTax.curyTaxableAmt, APTax.curyRetainedTaxableAmt, APTax.curyTaxableDiscountAmt>(e.Row, e.OldRow);
			ResetPPVValid(e.Row?.TaxID != null && !isPPVValid);
		}

		protected virtual void _(Events.RowInserted<APInvoiceDiscountDetail> e) => ResetPPVValid(e.Row?.DiscountSequenceID != null);
		protected virtual void _(Events.RowDeleted<APInvoiceDiscountDetail> e) => ResetPPVValid();
		protected virtual void _(Events.RowUpdated<APInvoiceDiscountDetail> e)
		{
			bool isPPVValid = e.Cache.ObjectsEqual<APInvoiceDiscountDetail.discountID, APInvoiceDiscountDetail.discountSequenceID,
				APInvoiceDiscountDetail.curyDiscountableAmt, APInvoiceDiscountDetail.discountPct>(e.Row, e.OldRow);
			ResetPPVValid(e.Row?.DiscountSequenceID != null && !isPPVValid);
		}

		protected virtual void _(Events.RowUpdated<APTran> e)
		{
			bool isPPVValid = e.Cache.ObjectsEqual<APTran.curyTranAmt, APTran.curyTaxableAmt, APTran.curyRetainageAmt,
				APTran.groupDiscountRate, APTran.documentDiscountRate>(e.Row, e.OldRow);
			ResetPPVValid(!isPPVValid && !SkipPPVCalculation(e.Row));
		}

		protected virtual void ResetPPVValid(bool reset = true)
		{
			if (!reset || Base.Document.Current?.Released == true)
				return;

			Base.Document.Current.IsExpectedPPVValid = false;
			Base.Document.Cache.MarkUpdated(Base.Document.Current);
		}

		#endregion

		protected virtual void _(Events.RowUpdated<APInvoice> e)
		{
			if (e.Row.Hold == false && e.Row.Hold != e.OldRow?.Hold)
			{
				RecalculatePPV();
			}
		}

		protected virtual void _(Events.RowPersisting<APTran> e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert)
			{
				var receiptUnderCorrection = GetReceiptUnderCorrection(e.Row);
				if (receiptUnderCorrection != null)
				{
					if (e.Cache.RaiseExceptionHandling<APTran.receiptNbr>(e.Row, e.Row.ReceiptNbr,
						new PXSetPropertyException<APTran.receiptNbr>(Messages.LinkedPOReceiptUnderCorrectionOrCanceled, PXErrorLevel.RowError, receiptUnderCorrection.ReceiptNbr)))
					{
						throw new PXRowPersistingException(PXDataUtils.FieldName<APTran.receiptNbr>(), e.Row.ReceiptNbr, Messages.LinkedPOReceiptUnderCorrectionOrCanceled, receiptUnderCorrection.ReceiptNbr);
					}
				}
			}
		}

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public bool PrePersist(
			Func<bool> base_PrePersist)
		{
			if (Base.Document.Current != null && Base.Document.Current.Released != true)
				RecalculatePPV();

			return base_PrePersist();
		}

		protected override Amount GetExpensePostingAmount(PXGraph graph, APTran tran, APInvoice invoice)
		{
			APTax apTax = new PXSelect<APTax,
				Where<APTax.tranType, Equal<Required<APTran.tranType>>,
					And<APTax.refNbr, Equal<Required<APTran.refNbr>>,
					And<APTax.lineNbr, Equal<Required<APTran.lineNbr>>>>>>(graph)
				.Select(tran.TranType, tran.RefNbr, tran.LineNbr)
				.FirstOrDefault() ?? new APTax();

			TX.Tax tax = TX.Tax.PK.Find(graph, apTax.TaxID) ?? new TX.Tax();

			Func<decimal, decimal> roundingFunction = amount =>
				CM.PXDBCurrencyAttribute.Round(graph.Caches[typeof(APTran)], tran, amount, CM.CMPrecision.TRANCURY);

			return APReleaseProcess.GetExpensePostingAmount(graph, tran, apTax, tax, invoice, roundingFunction, roundingFunction);
		}

		protected virtual void RecalculatePPV()
		{
			if (Base.Document.Current.IsExpectedPPVValid == true)
				return;

			foreach (APTran tran in GetLinesToRecalculatePPV())
			{
				if (tran.POAccrualType == null)
					continue;

				POAccrualStatus poAccrual = POAccrualStatus.PK.FindDirty(Base, tran.POAccrualRefNoteID, tran.POAccrualLineNbr, tran.POAccrualType);
				if (poAccrual == null)
					continue;

				tran.ExpectedPPVAmount = CalculatePPV(Base.Document.Current, tran, poAccrual).PPVAmount;
				Base.Transactions.Update(tran);
			}

			Base.Document.Current.IsExpectedPPVValid = true;
			Base.Document.Cache.MarkUpdated(Base.Document.Current);
		}

		protected virtual IEnumerable<APTran> GetLinesToRecalculatePPV()
		{
			return Base.Transactions.Select().RowCast<APTran>()
				.Where(tran => !SkipPPVCalculation(tran));
		}

		protected virtual bool SkipPPVCalculation(APTran tran) =>
			tran?.PONbr == null && tran?.ReceiptNbr == null || tran.LineType.IsIn(POLineType.Service, POLineType.Freight, POLineType.Description, SO.SOLineType.Discount);
	}
}
