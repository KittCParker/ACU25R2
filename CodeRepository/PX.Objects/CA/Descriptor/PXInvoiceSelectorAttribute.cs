using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.GL;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.CA.BankStatementHelpers;

namespace PX.Objects.CA
{
	public class PXInvoiceSelectorAttribute : PXCustomSelectorAttribute
	{
		protected Type _BatchModule;

		public PXInvoiceSelectorAttribute(Type BatchModule)
			: base(typeof(GeneralInvoice.refNbr),
				typeof(GeneralInvoice.refNbr),
				typeof(GeneralInvoice.docDate),
				typeof(GeneralInvoice.finPeriodID),
				typeof(GeneralInvoice.vendorBAccountID),
				typeof(GeneralInvoice.customerBAccountID),
				typeof(GeneralInvoice.locationID),
				typeof(GeneralInvoice.curyID),
				typeof(GeneralInvoice.curyOrigDocAmt),
				typeof(GeneralInvoice.curyDocBal),
				typeof(GeneralInvoice.dueDate),
				typeof(GeneralInvoice.branchID),
				typeof(GeneralInvoice.apExtRefNbr),
				typeof(GeneralInvoice.arExtRefNbr),
				typeof(GeneralInvoice.description))
		{
			this._BatchModule = BatchModule;
		}

		protected virtual IEnumerable GetRecords(string refNbr)
		{
			PXCache cache = this._Graph.Caches[BqlCommand.GetItemType(this._BatchModule)];
			PXCache adjustments = this._Graph.Caches[typeof(CABankTranAdjustment)];
			PXCache bankTrans = this._Graph.Caches[typeof(CABankTran)];
			CABankTran currentBankTran = (CABankTran)bankTrans.Current;
			object current = null;
			foreach (object item in PXView.Currents)
			{
				if (item != null && (item.GetType() == typeof(CABankTranAdjustment) || item.GetType().IsSubclassOf(typeof(CABankTranAdjustment))))
				{
					current = item;
					break;
				}
			}
			if (current == null)
			{
				current = adjustments.Current;
			}

			CABankTranAdjustment currentAdj = current as CABankTranAdjustment;
			if (cache.Current == null) yield break;
			string tranModule = (string)cache.GetValue(cache.Current, this._BatchModule.Name);
			switch (tranModule)
			{
				case GL.BatchModule.AP:
					foreach (APAdjust.APInvoice apInvoice in GetRecordsAP(currentAdj, currentBankTran, adjustments, this._Graph, refNbr))
					{
						GeneralInvoice gInvoice = new GeneralInvoice();
						gInvoice.RefNbr = apInvoice.RefNbr;
						gInvoice.BranchID = apInvoice.BranchID;
						gInvoice.OrigModule = apInvoice.OrigModule;
						gInvoice.DocType = apInvoice.DocType;
						gInvoice.DocDate = apInvoice.DocDate;
						gInvoice.FinPeriodID = apInvoice.FinPeriodID;
						gInvoice.BAccountID = apInvoice.VendorID;
						gInvoice.LocationID = apInvoice.VendorLocationID;
						gInvoice.CuryID = apInvoice.CuryID;
						gInvoice.CuryOrigDocAmt = apInvoice.CuryOrigDocAmt;
						gInvoice.CuryDocBal = apInvoice.CuryDocBal;
						gInvoice.Status = apInvoice.Status;
						gInvoice.DueDate = apInvoice.DueDate;
						gInvoice.Description = apInvoice.DocDesc;
						gInvoice.ExtRefNbr = apInvoice.InvoiceNbr;
						yield return gInvoice;
					}
					break;
				case GL.BatchModule.AR:
					foreach (ARAdjust.ARInvoice arInvoice in GetRecordsAR(currentAdj, currentBankTran, adjustments, this._Graph, refNbr))
					{
						GeneralInvoice gInvoice = new GeneralInvoice();
						gInvoice.RefNbr = arInvoice.RefNbr;
						gInvoice.BranchID = arInvoice.BranchID;
						gInvoice.OrigModule = arInvoice.OrigModule;
						gInvoice.DocType = arInvoice.DocType;
						gInvoice.DocDate = arInvoice.DocDate;
						gInvoice.FinPeriodID = arInvoice.FinPeriodID;
						gInvoice.BAccountID = arInvoice.CustomerID;
						gInvoice.LocationID = arInvoice.CustomerLocationID;
						gInvoice.CuryID = arInvoice.CuryID;
						gInvoice.CuryOrigDocAmt = arInvoice.CuryOrigDocAmt;
						gInvoice.CuryDocBal = arInvoice.CuryDocBal;
						gInvoice.Status = arInvoice.Status;
						gInvoice.DueDate = arInvoice.DueDate;
						gInvoice.Description = arInvoice.DocDesc;
						gInvoice.ExtRefNbr = arInvoice.InvoiceNbr;
						yield return gInvoice;
					}
					break;
			}
		}

		public static IEnumerable<ARAdjust.ARInvoice> GetRecordsAR(CABankTranAdjustment currentAdj, CABankTran currentBankTran, PXCache adjustments, PXGraph graph, string refNbr = null)
		{
			foreach (ARAdjust.ARInvoice result in GetRecordsAR(currentAdj.AdjdDocType, currentAdj.TranID, currentAdj.AdjNbr, currentBankTran, adjustments, graph, refNbr))
			{
				yield return result;
			}
		}
		public static IEnumerable<APAdjust.APInvoice> GetRecordsAP(CABankTranAdjustment currentAdj, CABankTran currentBankTran, PXCache adjustments, PXGraph graph, string refNbr = null)
		{
			foreach (APAdjust.APInvoice result in GetRecordsAP(currentAdj.AdjdDocType, currentAdj.TranID, currentAdj.AdjNbr, currentBankTran, adjustments, graph, refNbr))
			{
				yield return result;
			}
		}
		public static IEnumerable<ARAdjust.ARInvoice> GetRecordsAR(string AdjdDocType, int? TranID, int? AdjNbr, CABankTran currentBankTran, PXCache adjustments, PXGraph graph, string refNbr = null)
		{
			PXSelectBase<ARAdjust.ARInvoice> sel = new SelectFrom<ARAdjust.ARInvoice>
				.LeftJoin<CABankTranMatch>.On<CABankTranMatch.docModule.IsEqual<GL.BatchModule.moduleAR>
					.And<CABankTranMatch.docType.IsEqual<ARAdjust.ARInvoice.docType>>
					.And<CABankTranMatch.docRefNbr.IsEqual<ARAdjust.ARInvoice.refNbr>>
					.And<CABankTranMatch.tranID.IsNotEqual<@P.AsInt>>>
				.LeftJoin<ARAdjust>.On<
					ARAdjust.adjdDocType.IsEqual<ARAdjust.ARInvoice.docType>
					.And<ARAdjust.adjdRefNbr.IsEqual<ARAdjust.ARInvoice.refNbr>>
					.And<ARAdjust.adjgDocType.IsNotEqual<@P.AsString.ASCII>>
					.And<ARAdjust.released.IsEqual<boolFalse>>
					.And<ARAdjust.voided.IsEqual<boolFalse>>
				>
				.LeftJoin<ARAdjust2>.On<
					ARAdjust2.adjgDocType.IsEqual<ARAdjust.ARInvoice.docType>
					.And<ARAdjust2.adjgRefNbr.IsEqual<ARAdjust.ARInvoice.refNbr>>
					.And<ARAdjust2.ARInvoice.docType.IsEqual<ARDocType.prepaymentInvoice>>
					.And<ARAdjust2.released.IsEqual<boolFalse>>
					.And<ARAdjust2.voided.IsEqual<boolFalse>>
				>
				.LeftJoin<CABankTranAdjustment>.On<CABankTranAdjustment.adjdModule.IsEqual<BatchModule.moduleAR>
					.And<CABankTranAdjustment.adjdDocType.IsEqual<ARAdjust.ARInvoice.docType>>
					.And<CABankTranAdjustment.adjdRefNbr.IsEqual<ARAdjust.ARInvoice.refNbr>>
					.And<CABankTranAdjustment.released.IsEqual<boolFalse>>
					.And<Where<
						CABankTranAdjustment.tranID.IsNotEqual<@P.AsInt>
							.Or<@P.AsInt.IsNull>
							.Or<CABankTranAdjustment.adjNbr.IsNotEqual<@P.AsInt>>>>>
				.LeftJoin<CABankTran>.On<CABankTran.tranID.IsEqual<CABankTranAdjustment.tranID>>
				.Where<ARAdjust.ARInvoice.customerID.IsInSubselect<
					SearchFor<PX.Objects.AR.Override.BAccount.bAccountID>.In<SelectFrom<PX.Objects.AR.Override.BAccount>
						.Where<PX.Objects.AR.Override.BAccount.bAccountID.IsEqual<@P.AsInt>
							.Or<PX.Objects.AR.Override.BAccount.consolidatingBAccountID.IsEqual<@P.AsInt>
								.And<PX.Objects.AR.Override.BAccount.consolidateToParent.IsEqual<True>>>>>
					>
					.And<ARAdjust.ARInvoice.docType.IsEqual<@P.AsString.ASCII>>
					.And<ARAdjust.ARInvoice.released.IsEqual<boolTrue>>
					.And<ARAdjust.ARInvoice.openDoc.IsEqual<boolTrue>>
					.And<ARAdjust.adjgRefNbr.IsNull>
					.And<ARAdjust2.adjgRefNbr.IsNull>
					.And<ARAdjust.ARInvoice.pendingPPD.IsNotEqual<True>>
					.And<CABankTranAdjustment.adjdRefNbr.IsNull.Or<CABankTran.origModule.IsNotEqual<BatchModule.moduleAR>>>

				>
				.View(graph);

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
			{
				if (currentBankTran.CuryDebitAmt > 0)
				{
					sel.WhereAnd<Where<ARInvoice.docType.IsNotEqual<ARDocType.prepaymentInvoice>
						.Or<ARInvoice.docType.IsEqual<ARDocType.prepaymentInvoice>.And<ARInvoice.pendingPayment.IsEqual<True>>>>>();
				}
				else
				{
					sel.WhereAnd<Where<ARInvoice.docType.IsNotEqual<ARDocType.prepaymentInvoice>
						.Or<ARInvoice.docType.IsEqual<ARDocType.prepaymentInvoice>.And<ARInvoice.pendingPayment.IsNotEqual<True>>>>>();
				}
			}

			if (!string.IsNullOrEmpty(refNbr))
			{
				sel.WhereAnd<Where<ARAdjust.ARInvoice.refNbr, Equal<Required<ARAdjust.ARInvoice.refNbr>>>>();
			}

			foreach (PXResult<ARAdjust.ARInvoice, CABankTranMatch> result in
								sel.Select(currentBankTran.TranID, AdjdDocType, TranID, AdjNbr, AdjNbr, currentBankTran.PayeeBAccountID, currentBankTran.PayeeBAccountID, AdjdDocType, refNbr))
			{
				ARAdjust.ARInvoice aRInvoice = result;
				CABankTranMatch match = result;

				if (ShouldSkipRecord(match, aRInvoice, adjustments, TranID, AdjNbr, graph, BatchModule.AR))
				{
					continue;
				}

				yield return aRInvoice;
			}
		}
		public static IEnumerable<APAdjust.APInvoice> GetRecordsAP(string AdjdDocType, int? TranID, int? AdjNbr, CABankTran currentBankTran, PXCache adjustments, PXGraph graph, string refNbr = null)
		{
			PXSelectBase<APAdjust.APInvoice> sel = new PXSelectJoin<APAdjust.APInvoice,
										LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<GL.BatchModule.moduleAP>,
											And<CABankTranMatch.docType, Equal<APAdjust.APInvoice.docType>,
											And<CABankTranMatch.docRefNbr, Equal<APAdjust.APInvoice.refNbr>,
											And<CABankTranMatch.tranID, NotEqual<Required<CABankTran.tranID>>>>>>,
									   LeftJoin<APAdjust, On<APAdjust.adjdDocType, Equal<APAdjust.APInvoice.docType>,
										   And<APAdjust.adjdRefNbr, Equal<APAdjust.APInvoice.refNbr>, And<APAdjust.released, Equal<boolFalse>>>>,
									   LeftJoin<CABankTranAdjustment, On<CABankTranAdjustment.adjdModule, Equal<BatchModule.moduleAP>,
										And<CABankTranAdjustment.adjdDocType, Equal<APAdjust.APInvoice.docType>,
										And<CABankTranAdjustment.adjdRefNbr, Equal<APAdjust.APInvoice.refNbr>, And<CABankTranAdjustment.released, Equal<boolFalse>,
											   And<Where<CABankTranAdjustment.tranID,
													NotEqual<Required<CABankTranAdjustment.tranID>>,
													Or<Required<CABankTranAdjustment.adjNbr>, IsNull,
													Or<CABankTranAdjustment.adjNbr, NotEqual<Required<CABankTranAdjustment.adjNbr>>>>>>>>>>,
									   LeftJoin<AP.Standalone.APPayment, On<AP.Standalone.APPayment.docType, Equal<APAdjust.APInvoice.docType>,
										   And<AP.Standalone.APPayment.refNbr, Equal<APAdjust.APInvoice.refNbr>, And<
										   Where<AP.Standalone.APPayment.docType, Equal<APDocType.prepayment>, Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>>>>>>,
									   LeftJoin<CABankTran, On<CABankTran.tranID, Equal<CABankTranAdjustment.tranID>>>>>>>,
									   Where<APAdjust.APInvoice.vendorID, Equal<Optional<CABankTran.payeeBAccountID>>, And<APAdjust.APInvoice.docType, Equal<Optional<CABankTranAdjustment.adjdDocType>>,
									   And2<Where<APAdjust.APInvoice.released, Equal<True>, Or<APAdjust.APInvoice.prebooked, Equal<True>>>, And<APAdjust.APInvoice.openDoc, Equal<boolTrue>,
									   And2<Where<CABankTranAdjustment.adjdRefNbr, IsNull, Or<CABankTran.origModule, NotEqual<BatchModule.moduleAP>>>, And<APAdjust.adjgRefNbr, IsNull,
										  And2<Where<AP.Standalone.APPayment.refNbr, IsNull, And<Required<CABankTran.docType>, NotEqual<APDocType.refund>,
										   Or<AP.Standalone.APPayment.refNbr, IsNotNull, And<Required<CABankTran.docType>, Equal<APDocType.refund>,
										   Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>, And<Required<CABankTran.docType>, Equal<APDocType.check>,
										   Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>, And<Required<CABankTran.docType>, Equal<APDocType.voidCheck>>>>>>>>>,
										And<Where<APAdjust.APInvoice.docDate, LessEqual<Required<CABankTran.matchingPaymentDate>>,
											And<APAdjust.APInvoice.finPeriodID, LessEqual<Required<CABankTran.matchingfinPeriodID>>,
											Or<Current<APSetup.earlyChecks>, Equal<True>,
												And<Required<CABankTran.docType>, NotEqual<APDocType.refund>>>>>>>>>>>>>>(graph);

			if (!string.IsNullOrEmpty(refNbr))
			{
				sel.WhereAnd<Where<APAdjust.APInvoice.refNbr, Equal<Required<APAdjust.APInvoice.refNbr>>>>();
			}
			foreach (PXResult<APAdjust.APInvoice, CABankTranMatch> result in sel.
								 Select(new object[] { currentBankTran.TranID, TranID, AdjNbr, AdjNbr, currentBankTran.PayeeBAccountID, AdjdDocType, currentBankTran.DocType, currentBankTran.DocType, currentBankTran.DocType, currentBankTran.DocType, currentBankTran.MatchingPaymentDate, currentBankTran.MatchingFinPeriodID, currentBankTran.DocType, refNbr }))
			{
				APAdjust.APInvoice aPInvoice = result;
				CABankTranMatch match = result;

				bool hasDiffrentInvoiceBaseCurrency = PXAccess.GetBranch(aPInvoice.BranchID).BaseCuryID != PXAccess.GetBranch(graph.Accessinfo.BranchID).BaseCuryID;

				if (hasDiffrentInvoiceBaseCurrency || ShouldSkipRecord(match, aPInvoice, adjustments, TranID, AdjNbr, graph, BatchModule.AP))
				{
					continue;
				}

				yield return aPInvoice;
			}
		}

		/// <summary>
		/// The handler of the <tt>FieldVerifying</tt> event.
		/// </summary>
		/// <param name="sender">The cache object that has raised the event.</param>
		/// <param name="e">The event arguments.</param>
		public override void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (!ValidateValue)
				return;

			if (e.NewValue == null)
			{
				return;
			}

			if (sender.Keys.Count == 0 || _FieldName != sender.Keys[sender.Keys.Count - 1])
			{
				List<object> records = sender.Graph.Views[_ViewName].SelectMultiBound(new object[] { e.Row }, new object[] { e.NewValue });
				PXCache cache = sender.Graph.Caches[BqlCommand.GetItemType(ForeignField)];
				foreach (object rec in records)
				{
					object item = PXResult.UnwrapMain(rec);
					object val = cache.GetValue(item, ForeignField.Name);
					if (Equals(val, e.NewValue))
						return;
					if (val is Array && e.NewValue is Array
						&& ((Array)val).Length == ((Array)e.NewValue).Length)
					{
						bool meet = true;
						for (int i = 0; i < ((Array)val).Length; i++)
						{
							if (!(meet = meet && Equals(((Array)val).GetValue(i), ((Array)e.NewValue).GetValue(i))))
							{
								break;
							}
						}
						if (meet)
						{
							return;
						}
					}
				}
				throw new PXSetPropertyException(ErrorMessages.ElementDoesntExist, $"[{_FieldName}]");
			}
		}


		protected static bool ShouldSkipRecord(CABankTranMatch match, CM.IRegister invoice, PXCache adjustments, int? TranID, int? AdjNbr, PXGraph graph, string module)
		{
			bool skipRecord = IsAlreadyMatched(match, invoice, graph, module) || IsAlreadySelected(adjustments, invoice, TranID, AdjNbr);
			return skipRecord;
		}

		protected static bool IsAlreadyMatched(CABankTranMatch match, CM.IRegister invoice, PXGraph graph, string module)
		{
			if (match.TranID != null && match.LineNbr != null)
			{
				return true;
			}

			foreach (CABankTranMatch cachedMatch in graph.Caches[typeof(CABankTranMatch)].Inserted)
			{
				if (cachedMatch.DocModule == module && cachedMatch.DocType == invoice.DocType && cachedMatch.DocRefNbr == invoice.RefNbr)
				{
					return true;
				}
			}

			return false;
		}

		protected static bool IsAlreadySelected(PXCache adjustments, CM.IRegister invoice, int? TranID, int? AdjNbr)
		{
			foreach (CABankTranAdjustment adj in adjustments.Inserted)
			{
				if ((adj.AdjdDocType == invoice.DocType && adj.AdjdRefNbr == invoice.RefNbr && (adj.TranID != TranID || adj.AdjNbr != AdjNbr)
				|| (adj.AdjdDocType == invoice.DocType && adj.AdjdRefNbr == invoice.RefNbr)))
				{
					return true;
				}
			}

			return false;
		}
	}
}
