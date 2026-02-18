using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.GL;
using System;
using CATranExt = PX.Objects.CA.BankStatementHelpers.CATranExt;
using CATran2 = PX.Objects.CA.BankStatementHelpers.CATran2;
using IMatchSettings = PX.Objects.CA.BankStatementHelpers.IMatchSettings;
using PX.Objects.CA.Utility;
using System.Collections.Generic;
using PX.Objects.CN.Common.Extensions;


namespace PX.Objects.CA.Repositories
{
	public class CABankTransactionsRepository : ICABankTransactionsRepository
	{
		public virtual PXResultset<CATranExt> SearchForMatchingTransactions(PXGraph graph, CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool bestMatchOnly = false)
		{
			if (!bestMatchOnly || (string.IsNullOrEmpty(aDetail.ExtRefNbr) ||
				aDetail.ExtRefNbr.Length <= MatchingComparatorDefaults.MinAllowedExtRefNbrLength ||
				GetRefNbrCompareWeight(aSettings) <= MatchingComparatorDefaults.MinRefNbrCompareWeight))
			{

				var cmd = new PXSelectReadonly2<CATranExt,
						LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<CATranExt.referenceID>>,
						LeftJoin<CATran2, On<CATran2.cashAccountID, Equal<CATranExt.cashAccountID>,
							And<CATran2.voidedTranID, Equal<CATranExt.tranID>,
							And<True, Equal<Required<CASetup.skipVoided>>>>>,
						LeftJoin<CABankTranMatch2, On<CABankTranMatch2.cATranID, Equal<CATranExt.tranID>,
							And<CABankTranMatch2.tranType, Equal<Required<CABankTran.tranType>>>>,
						LeftJoin<CABatchDetailOrigDocAggregate, On<CABatchDetailOrigDocAggregate.origModule, Equal<CATranExt.origModule>,
							And<CABatchDetailOrigDocAggregate.origDocType, Equal<CATranExt.origTranType>,
							And<CABatchDetailOrigDocAggregate.origRefNbr, Equal<CATranExt.origRefNbr>,
							And<CATranExt.isPaymentChargeTran, Equal<False>>>>>,
						LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<BatchModule.moduleAP>,
							And<CABankTranMatch.docType, Equal<CATranType.cABatch>,
							And<CABankTranMatch.docRefNbr, Equal<CABatchDetailOrigDocAggregate.batchNbr>,
							And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>>>>>>>>,
						Where<CATranExt.cashAccountID, Equal<Required<CABankTran.cashAccountID>>,
							And<CATranExt.tranDate, Between<Required<CATranExt.tranDate>, Required<CATranExt.tranDate>>,
							And<CATranExt.curyID, Equal<Required<CATranExt.curyID>>>>>>(graph);

				if (aDetail.MultipleMatchingToPayments == true && aDetail.MatchReceiptsAndDisbursements != true)
				{
					if (aDetail.CuryTranAmt.Value > 0)
					{
						cmd.WhereAnd<Where<CATranExt.curyTranAmt, LessEqual<Required<CATranExt.curyTranAmt>>,
											And<CATranExt.curyTranAmt, GreaterEqual<Zero>>>>();
					}
					else
					{
						cmd.WhereAnd<Where<CATranExt.curyTranAmt, GreaterEqual<Required<CATranExt.curyTranAmt>>,
											And<CATranExt.curyTranAmt, LessEqual<Zero>>>>();
					}
				}
				else if (aDetail.MatchReceiptsAndDisbursements != true)
				{
					cmd.WhereAnd<Where<CATranExt.curyTranAmt, Equal<Required<CATranExt.curyTranAmt>>>>();
				}

				if (aSettings.SkipVoided == true)
				{
					cmd.WhereAnd<Where<CATranExt.voidedTranID, IsNull, And<CATran2.tranID, IsNull>>>();
				}
				if ((graph.Caches[typeof(CASetup)].Current as CASetup).SkipReconciled == true)
				{
					cmd.WhereAnd<Where<CATranExt.reconciled, Equal<False>>>();
				}

				return cmd.Select(aSettings.SkipVoided, aDetail.TranType, aDetail.TranType, aDetail.CashAccountID, tranDateRange.first, tranDateRange.second, curyID, aDetail.CuryTranAmt.Value);
			}
			else
			{
				var cmd1 = new PXSelectReadonly2<CATranExt,
						LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<CATranExt.referenceID>>,
						LeftJoin<CATran2, On<CATran2.cashAccountID, Equal<CATranExt.cashAccountID>,
							And<CATran2.voidedTranID, Equal<CATranExt.tranID>,
							And<True, Equal<Required<CASetup.skipVoided>>>>>,
						LeftJoin<CABankTranMatch2, On<CABankTranMatch2.cATranID, Equal<CATranExt.tranID>,
							And<CABankTranMatch2.tranType, Equal<Required<CABankTran.tranType>>>>,
						LeftJoin<CABatchDetailOrigDocAggregate, On<CABatchDetailOrigDocAggregate.origModule, Equal<CATranExt.origModule>,
							And<CABatchDetailOrigDocAggregate.origDocType, Equal<CATranExt.origTranType>,
							And<CABatchDetailOrigDocAggregate.origRefNbr, Equal<CATranExt.origRefNbr>,
							And<CATranExt.isPaymentChargeTran, Equal<False>>>>>,
						LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<BatchModule.moduleAP>,
							And<CABankTranMatch.docType, Equal<CATranType.cABatch>,
							And<CABankTranMatch.docRefNbr, Equal<CABatchDetailOrigDocAggregate.batchNbr>,
							And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>>>>>>>>,
						Where<CATranExt.cashAccountID, Equal<Required<CABankTran.cashAccountID>>,
							And<CATranExt.tranDate, Between<Required<CATranExt.tranDate>, Required<CATranExt.tranDate>>,
							And<CATranExt.curyID, Equal<Required<CATranExt.curyID>>,
							And<CATranExt.curyTranAmt,Equal<Required<CATranExt.curyTranAmt>>,
							And<CATranExt.extRefNbr,GreaterEqual<Required<CATranExt.extRefNbr>>>>>>>,
						OrderBy<Asc<CATranExt.extRefNbr>>>(graph);

				if (aSettings.SkipVoided == true)
				{
					cmd1.WhereAnd<Where<CATranExt.voidedTranID, IsNull, And<CATran2.tranID, IsNull>>>();
				}
				if ((graph.Caches[typeof(CASetup)].Current as CASetup).SkipReconciled == true)
				{
					cmd1.WhereAnd<Where<CATranExt.reconciled, Equal<False>>>();
				}
				
				PXResultset<CATranExt> result = new PXResultset<CATranExt>();
				foreach(PXResult<CATranExt> iRes1 in cmd1.SelectWindowed(0, 5, aSettings.SkipVoided, aDetail.TranType, aDetail.TranType, aDetail.CashAccountID, tranDateRange.first, tranDateRange.second, curyID, aDetail.CuryTranAmt.Value, aDetail.ExtRefNbr?.Trim()))
				{
					result.Add(iRes1);
				}

				var cmd2 = new PXSelectReadonly2<CATranExt,
						LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<CATranExt.referenceID>>,
						LeftJoin<CATran2, On<CATran2.cashAccountID, Equal<CATranExt.cashAccountID>,
							And<CATran2.voidedTranID, Equal<CATranExt.tranID>,
							And<True, Equal<Required<CASetup.skipVoided>>>>>,
						LeftJoin<CABankTranMatch2, On<CABankTranMatch2.cATranID, Equal<CATranExt.tranID>,
							And<CABankTranMatch2.tranType, Equal<Required<CABankTran.tranType>>>>,
						LeftJoin<CABatchDetailOrigDocAggregate, On<CABatchDetailOrigDocAggregate.origModule, Equal<CATranExt.origModule>,
							And<CABatchDetailOrigDocAggregate.origDocType, Equal<CATranExt.origTranType>,
							And<CABatchDetailOrigDocAggregate.origRefNbr, Equal<CATranExt.origRefNbr>,
							And<CATranExt.isPaymentChargeTran, Equal<False>>>>>,
						LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<BatchModule.moduleAP>,
							And<CABankTranMatch.docType, Equal<CATranType.cABatch>,
							And<CABankTranMatch.docRefNbr, Equal<CABatchDetailOrigDocAggregate.batchNbr>,
							And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>>>>>>>>,
						Where<CATranExt.cashAccountID, Equal<Required<CABankTran.cashAccountID>>,
							And<CATranExt.tranDate, Between<Required<CATranExt.tranDate>, Required<CATranExt.tranDate>>,
							And<CATranExt.curyID, Equal<Required<CATranExt.curyID>>,
							And<CATranExt.curyTranAmt, Equal<Required<CATranExt.curyTranAmt>>,
							And<Where<CATranExt.extRefNbr, Less<Required<CATranExt.extRefNbr>>,
								Or<CATranExt.extRefNbr, IsNull>>>>>>>,
						OrderBy<Desc<CATranExt.extRefNbr>>>(graph);
				if (aSettings.SkipVoided == true)
				{
					cmd2.WhereAnd<Where<CATranExt.voidedTranID, IsNull, And<CATran2.tranID, IsNull>>>();
				}
				if ((graph.Caches[typeof(CASetup)].Current as CASetup).SkipReconciled == true)
				{
					cmd2.WhereAnd<Where<CATranExt.reconciled, Equal<False>>>();
				}

				foreach (PXResult<CATranExt> iRes2 in cmd2.SelectWindowed(0, 5, aSettings.SkipVoided, aDetail.TranType, aDetail.TranType, aDetail.CashAccountID, tranDateRange.first, tranDateRange.second, curyID, aDetail.CuryTranAmt.Value, aDetail.ExtRefNbr?.Trim()))
				{
					result.Add(iRes2);
				}
				return result;
			}
		}

		public virtual PXResultset<CABatch> SearchForMatchingCABatches(PXGraph graph, CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool allowUnreleased)
		{
			var cmd = new PXSelectJoin<CABatch,
							LeftJoin<CABatchDetail, On<CABatchDetail.batchNbr, Equal<CABatch.batchNbr>>,
							LeftJoin<Light.APPayment, On<Light.APPayment.docType, Equal<CABatchDetail.origDocType>,
								And<Light.APPayment.refNbr, Equal<CABatchDetail.origRefNbr>>>,
							LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<Light.APPayment.vendorID>>,
							LeftJoin<CABankTranMatch, On<CABankTranMatch.cATranID, Equal<Light.APPayment.cATranID>,
								And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>>>>>,
							 Where<CABatch.cashAccountID, Equal<Required<CABatch.cashAccountID>>,
								And2<Where<CABatch.released, Equal<True>, Or<Required<CASetup.allowMatchingToUnreleasedBatch>, Equal<True>>>,
								And<Where<CABatch.tranDate, Between<Required<CABatch.tranDate>, Required<CABatch.tranDate>>,
								And<CABatch.curyID, Equal<Required<CABatch.curyID>>,
								And<Where<CABatch.reconciled, Equal<False>, Or<Required<CASetup.skipReconciled>, Equal<False>>>>>>>>>>(graph);

			if (aDetail.MultipleMatchingToPayments == true && aDetail.MatchReceiptsAndDisbursements != true)
			{
				cmd.WhereAnd<Where<CABatch.curyDetailTotal, LessEqual<Required<CABatch.curyDetailTotal>>>>();
			}
			else if (aDetail.MatchReceiptsAndDisbursements != true)
			{
				cmd.WhereAnd<Where<CABatch.curyDetailTotal, Equal<Required<CABatch.curyDetailTotal>>>>();
			}

			if (aSettings.SkipVoided == true)
			{
				cmd.WhereAnd<Where<CABatch.voided, NotEqual<True>>>();
			}

			return cmd.Select(aDetail.TranType, aDetail.CashAccountID, allowUnreleased, tranDateRange.first, tranDateRange.second,
								 curyID, (graph.Caches[typeof(CASetup)].Current as CASetup).SkipReconciled ?? false, -1 * aDetail.CuryTranAmt.Value);
		}

		public virtual PXResultset<CABatchDetailOrigDocAggregate> SearchForMatchesInCABatches(PXGraph graph, string tranType, string batchNbr)
		{
			return PXSelectJoin<CABatchDetailOrigDocAggregate,
					InnerJoin<CATran, On<CATran.origModule, Equal<CABatchDetailOrigDocAggregate.origModule>,
						And<CATran.origTranType, Equal<CABatchDetailOrigDocAggregate.origDocType>,
						And<CATran.origRefNbr, Equal<CABatchDetailOrigDocAggregate.origRefNbr>,
						And<CATran.isPaymentChargeTran, Equal<False>>>>>,
					InnerJoin<CABankTranMatch, On<CABankTranMatch.cATranID, Equal<CATran.tranID>,
						And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>>>,
					Where<CABatchDetailOrigDocAggregate.batchNbr, Equal<Required<CABatch.batchNbr>>>>.Select(graph, tranType, batchNbr);
		}

		public virtual PXResultset<CABankTranMatch> SearchForTranMatchForCABatch(PXGraph graph, string batchNbr)
		{
			return PXSelect<CABankTranMatch, Where<CABankTranMatch.docRefNbr, Equal<Required<CABankTranMatch.docRefNbr>>,
					And<CABankTranMatch.docType, Equal<CATranType.cABatch>,
					And<CABankTranMatch.docModule, Equal<BatchModule.moduleAP>>>>>.Select(graph, batchNbr);
		}

		/// <summary>
		/// Searches in database AR invoices, based on the the information in CABankTran record.
		/// The field used for the search are  - BAccountID and InvoiceInfo. First it is searching a invoice by it RefNbr, 
		/// then (if not found) - by invoiceNbr. 
		/// </summary>
		/// <param name="aRow">parameters for the search. The field used for the search are  - BAccountID and InvoiceInfo.</param>
		///	<returns>Returns null if nothing is found and PXResult<ARInvoice,ARAdjust> in the case of success.
		///		ARAdjust record represents unreleased adjustment (payment), applied to this Invoice
		///	</returns>
		public virtual PXResult<ARInvoice, ARAdjust> FindARInvoiceByInvoiceInfo(PXGraph graph, CABankTran aRow)
		{
			PXResult<ARInvoice, ARAdjust> invResult = (PXResult<ARInvoice, ARAdjust>)PXSelectJoin<
				ARInvoice,
				LeftJoin<ARAdjust,
					On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
					And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
					And<ARAdjust.released, Equal<boolFalse>>>>>,
				Where<ARInvoice.docType, Equal<AR.ARInvoiceType.invoice>,
					And<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>>>>
				.Select(graph, aRow.InvoiceInfo);

			if (invResult == null)
			{
				invResult = (PXResult<ARInvoice, ARAdjust>)PXSelectJoin<
					ARInvoice,
					LeftJoin<ARAdjust,
						On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
						And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
						And<ARAdjust.released, Equal<boolFalse>>>>>,
					Where<ARInvoice.docType, Equal<AR.ARInvoiceType.invoice>,
						And<ARInvoice.invoiceNbr, Equal<Required<ARInvoice.invoiceNbr>>>>>
					.Select(graph, aRow.InvoiceInfo);
			}
			return invResult;
		}

		/// <summary>
		/// Searches in database AR invoices, based on the the information in the CABankTran record.
		/// The field used for the search are  - BAccountID and InvoiceInfo. First it is searching a invoice by it RefNbr, 
		/// then (if not found) - by invoiceNbr. 
		/// </summary>
		/// <param name="aRow">Parameters for the search. The field used for the search are  - BAccountID and InvoiceInfo.</param>
		/// <returns>Returns null if nothing is found and PXResult<APInvoice,APAdjust,APPayment> in the case of success.
		/// APAdjust record represents unreleased adjustment (payment), applied to this APInvoice</returns>
		public virtual PXResult<APInvoice, APAdjust, APPayment> FindAPInvoiceByInvoiceInfo(PXGraph graph, CABankTran aRow)
		{

			PXResult<APInvoice, APAdjust, APPayment> invResult = (PXResult<APInvoice, APAdjust, APPayment>)PXSelectJoin<
				APInvoice,
				LeftJoin<APAdjust,
					On<APAdjust.adjdDocType, Equal<APInvoice.docType>,
					And<APAdjust.adjdRefNbr, Equal<APInvoice.refNbr>,
					And<APAdjust.released, Equal<boolFalse>>>>,
				LeftJoin<APPayment,
					On<APPayment.docType, Equal<APInvoice.docType>,
					And<APPayment.refNbr, Equal<APInvoice.refNbr>,
					And<Where<APPayment.docType, Equal<APDocType.prepayment>,
						Or<APPayment.docType, Equal<APDocType.debitAdj>>>>>>>>,
				Where<APInvoice.docType, Equal<AP.APInvoiceType.invoice>,
					And<APInvoice.refNbr, Equal<Required<APInvoice.refNbr>>>>>
				.Select(graph, aRow.InvoiceInfo);


			if (invResult == null)
			{
				invResult = (PXResult<APInvoice, APAdjust, APPayment>)PXSelectJoin<
					APInvoice,
					LeftJoin<APAdjust,
						On<APAdjust.adjdDocType, Equal<APInvoice.docType>,
						And<APAdjust.adjdRefNbr, Equal<APInvoice.refNbr>,
						And<APAdjust.released, Equal<boolFalse>>>>,
					LeftJoin<APPayment,
						On<APPayment.docType, Equal<APInvoice.docType>,
						And<APPayment.refNbr, Equal<APInvoice.refNbr>,
						And<Where<APPayment.docType, Equal<APDocType.prepayment>,
							Or<APPayment.docType, Equal<APDocType.debitAdj>>>>>>>>,
					Where<APInvoice.docType, Equal<AP.APInvoiceType.invoice>,
						And<APInvoice.invoiceNbr, Equal<Required<APInvoice.invoiceNbr>>>>>
					.Select(graph, aRow.InvoiceInfo);

			}
			return invResult;
		}

		public virtual PXSelectBase<Light.APInvoice> CreateAPInvoiceQuery(PXGraph graph, CABankTran aDetail, CashAccount cashAccount, decimal? tranAmount, out List<object> bqlParams)
		{
			bqlParams = new List<object>() { aDetail.TranType, cashAccount.CuryID, aDetail.TranDate, aDetail.TranPeriodID };
			var aSettings = (IMatchSettings)cashAccount;
			var matchingService = graph.GetService<IMatchingService>();

			PXSelectBase<Light.APInvoice> sel = new PXSelectJoin<
					Light.APInvoice,
					LeftJoin<Light.BAccount,
						On<Light.BAccount.bAccountID, Equal<Light.APInvoice.vendorID>>,
					LeftJoin<CABankTranMatch,
						On<CABankTranMatch.docModule, Equal<GL.BatchModule.moduleAP>,
						And<CABankTranMatch.docType, Equal<Light.APInvoice.docType>,
						And<CABankTranMatch.docRefNbr, Equal<Light.APInvoice.refNbr>,
						And<CABankTranMatch.tranType, Equal<Required<CABankTranMatch.tranType>>>>>>,
					LeftJoin<Light.APAdjust,
						On<Light.APAdjust.adjdDocType, Equal<Light.APInvoice.docType>,
						And<Light.APAdjust.adjdRefNbr, Equal<Light.APInvoice.refNbr>,
						And<Light.APAdjust.released, Equal<boolFalse>>>>,
					LeftJoin<Light.APPayment,
						On<Light.APPayment.docType, Equal<Light.APInvoice.docType>,
						And<Light.APPayment.refNbr, Equal<Light.APInvoice.refNbr>>>,
					LeftJoin<Light.CABankTranAdjustment,
						On<Light.CABankTranAdjustment.adjdDocType, Equal<Light.APInvoice.docType>,
						And<Light.CABankTranAdjustment.adjdRefNbr, Equal<Light.APInvoice.refNbr>,
						And<Light.CABankTranAdjustment.adjdModule, Equal<BatchModule.moduleAP>,
						And<Light.CABankTranAdjustment.released, Equal<boolFalse>>>>>,
						LeftJoin<Light.Branch, On<Light.Branch.branchID, Equal<Light.APInvoice.branchID>>>>>>>>,
					Where<Light.APAdjust.adjgRefNbr, IsNull,
						And<Light.Branch.active, Equal<True>,
						And<Light.APInvoice.openDoc, Equal<True>,
						And<Light.APInvoice.released, Equal<True>,
						And<Light.APInvoice.curyDocBal, NotEqual<decimal0>,
						And<Light.APInvoice.curyID, Equal<Required<APInvoice.curyID>>,
						And<Where<Light.APInvoice.docDate, LessEqual<Required<Light.APInvoice.docDate>>,
							And<Light.APInvoice.finPeriodID, LessEqual<Required<Light.APInvoice.finPeriodID>>,
							Or<Current<APSetup.earlyChecks>, Equal<True>>>>>>>>>>>>(graph);

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
			{
				sel.WhereAnd<Where<Light.APRegister.docType, Equal<APDocType.prepaymentInvoice>,
							And<Light.APRegister.pendingPayment, Equal<True>,
							Or<Light.APRegister.docType, NotEqual<APDocType.prepaymentInvoice>>>>>();
			}

			if (aDetail.PayeeBAccountID == null || aDetail.MultipleMatching == false)
			{
				if (aDetail.DrCr == CA.CADrCr.CACredit)
				{
					if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
					{
						sel
						.WhereAnd<
						Where<Light.APInvoice.docType, Equal<APDocType.invoice>,
							Or<Light.APInvoice.docType, Equal<APDocType.prepaymentInvoice>>>>();
					}
					else
					{
						sel.WhereAnd<Where<Light.APInvoice.docType, Equal<APDocType.invoice>,
								And<Light.APPayment.refNbr, IsNull>>>();
					}
				}
				else
				{
					sel.WhereAnd<Where<Light.APInvoice.docType, Equal<APDocType.debitAdj>>>();
				}
			}
			else
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
				{
					sel.WhereAnd<
						Where<Light.APInvoice.docType, In3<APDocType.invoice, APDocType.debitAdj, APDocType.prepaymentInvoice, APDocType.creditAdj>>>();
				}
				else
				{
					sel.WhereAnd<
						Where<Light.APInvoice.docType, In3<APDocType.invoice, APDocType.debitAdj, APDocType.creditAdj>>>();
				}
			}

			if (aDetail.MultipleMatching == true)
			{
				bool hasCustomerOrCharge = !(aDetail.PayeeBAccountID == null && (aDetail.ChargeTypeID == null || aDetail.DrCr == aDetail.ChargeDrCr || aDetail.ChargeDrCr == null));

				if (aSettings.InvoiceFilterByDate == true)
				{
					Triplet<DateTime, DateTime, DateTime> tranDateRange = matchingService.GetInvoiceDateRangeForMatch(aDetail, aSettings);

					if (!hasCustomerOrCharge)
					{
						sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.APInvoice.discDate, Less<Required<Light.APInvoice.discDate>>,
											Or<Light.APInvoice.discDate, IsNull>>,
									And<Light.APInvoice.curyDocBal, LessEqual<Required<Light.APInvoice.curyDocBal>>,
									And<Where<Light.APInvoice.dueDate, GreaterEqual<Required<Light.APInvoice.dueDate>>,
										And<Light.APInvoice.dueDate, LessEqual<Required<Light.APInvoice.dueDate>>,
										Or<Light.APInvoice.dueDate, IsNull>>>>>>,
								Or<Where<Light.APInvoice.discDate, GreaterEqual<Required<Light.APInvoice.discDate>>,
									And<Sub<Light.APInvoice.curyDocBal, Light.APInvoice.curyDiscBal>, LessEqual<Required<Light.APInvoice.curyDocBal>>,
									And<Light.APInvoice.discDate, LessEqual<Required<Light.APInvoice.discDate>>>>>>>>();

						bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranAmount, tranDateRange.third });
					}
					else
					{
						sel.WhereAnd<
						Where2<
							Where<Light.APInvoice.dueDate, GreaterEqual<Required<Light.APInvoice.dueDate>>,
										And<Light.APInvoice.dueDate, LessEqual<Required<Light.APInvoice.dueDate>>,
										Or<Light.APInvoice.dueDate, IsNull>>>,
								Or<Where<Light.APInvoice.discDate, GreaterEqual<Required<Light.APInvoice.discDate>>,
									And<Light.APInvoice.discDate, LessEqual<Required<Light.APInvoice.discDate>>>>>>>();

						bqlParams.AddRange(new object[] { tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranDateRange.third });
					}
				}
				else
				{
					if (!hasCustomerOrCharge)
					{
						sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.APInvoice.discDate, Less<Required<Light.APInvoice.discDate>>,
											Or<Light.APInvoice.discDate, IsNull>>,
									And<Light.APInvoice.curyDocBal, LessEqual<Required<Light.APInvoice.curyDocBal>>>>,
								Or<Where<Light.APInvoice.discDate, GreaterEqual<Required<Light.APInvoice.discDate>>,
									And<Sub<Light.APInvoice.curyDocBal, Light.APInvoice.curyDiscBal>, LessEqual<Required<Light.APInvoice.curyDocBal>>>>>>>();

						bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, aDetail.TranDate, tranAmount });
					}
				}
			}
			else
			{
				if (aSettings.InvoiceFilterByDate == true)
				{
					Triplet<DateTime, DateTime, DateTime> tranDateRange = matchingService.GetInvoiceDateRangeForMatch(aDetail, aSettings);

					sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.APInvoice.discDate, Less<Required<Light.APInvoice.discDate>>,
											Or<Light.APInvoice.discDate, IsNull>>,
									And<Light.APInvoice.curyDocBal, Equal<Required<Light.APInvoice.curyDocBal>>,
									And<Where<Light.APInvoice.dueDate, GreaterEqual<Required<Light.APInvoice.dueDate>>,
										And<Light.APInvoice.dueDate, LessEqual<Required<Light.APInvoice.dueDate>>,
										Or<Light.APInvoice.dueDate, IsNull>>>>>>,
								Or<Where<Light.APInvoice.discDate, GreaterEqual<Required<Light.APInvoice.discDate>>,
									And<Sub<Light.APInvoice.curyDocBal, Light.APInvoice.curyDiscBal>, Equal<Required<Light.APInvoice.curyDocBal>>,
									And<Light.APInvoice.discDate, LessEqual<Required<APInvoice.discDate>>>>>>>>();

					bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranAmount, tranDateRange.third });
				}
				else
				{
					sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.APInvoice.discDate, Less<Required<Light.APInvoice.discDate>>,
											Or<Light.APInvoice.discDate, IsNull>>,
									And<Light.APInvoice.curyDocBal, Equal<Required<Light.APInvoice.curyDocBal>>>>,
								Or<Where<Light.APInvoice.discDate, GreaterEqual<Required<Light.APInvoice.discDate>>,
									And<Sub<Light.APInvoice.curyDocBal, Light.APInvoice.curyDiscBal>, Equal<Required<Light.APInvoice.curyDocBal>>>>>>>();

					bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, aDetail.TranDate, tranAmount });
				}
			}
			if (aDetail.PayeeBAccountID != null)
			{
				sel.WhereAnd<
					Where<Light.APInvoice.vendorID,
						Equal<Required<APInvoice.vendorID>>>>();

				bqlParams.Add(aDetail.PayeeBAccountID);
			}

			CashAccount cashAcc = null;
			if (aSettings.InvoiceFilterByCashAccount == true)
			{
				cashAcc = CashAccount.PK.Find(graph, aDetail.CashAccountID);
				sel.WhereAnd<
					Where<APInvoice.payAccountID,
							Equal<Required<Light.APInvoice.payAccountID>>,
						Or<Where<Light.APInvoice.payAccountID, IsNull,
							And<Light.APInvoice.branchID, Equal<Required<Light.APInvoice.branchID>>>>>>>();

				bqlParams.Add(aDetail.CashAccountID);
				bqlParams.Add(cashAcc.BranchID);
			}

			if (PXAccess.FeatureInstalled<FeaturesSet.interBranch>() == false)
			{
				cashAcc = cashAcc ?? CashAccount.PK.Find(graph, aDetail.CashAccountID);
				var organizationID = PXAccess.GetParentOrganizationID(cashAcc.BranchID);
				int[] childBranches = PXAccess.GetChildBranchIDs(organizationID);
				sel.WhereAnd<Where<Light.APInvoice.branchID, In<Required<Light.APInvoice.branchID>>>>();
				bqlParams.Add(childBranches);
			}

			return sel;
		}

		public virtual PXSelectBase<Light.ARInvoice> CreateARInvoiceQuery(PXGraph graph, CABankTran aDetail, CashAccount cashAccount, decimal? tranAmount, out List<object> bqlParams)
		{
			bqlParams = new List<object>() { aDetail.TranType, cashAccount.CuryID };
			var aSettings = (IMatchSettings)cashAccount;
			var matchingService = graph.GetService<IMatchingService>();

			PXSelectBase<Light.ARInvoice> sel = new PXSelectJoin<Light.ARInvoice,
				LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<Light.ARInvoice.customerID>>,
				LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<GL.BatchModule.moduleAR>,
					And<CABankTranMatch.docType, Equal<Light.ARInvoice.docType>,
					And<CABankTranMatch.docRefNbr, Equal<Light.ARInvoice.refNbr>,
						And<CABankTranMatch.tranType, Equal<Required<CABankTranMatch.tranType>>>>>>,
				LeftJoin<Light.ARAdjust, On<Light.ARAdjust.adjdDocType, Equal<Light.ARInvoice.docType>,
					And<Light.ARAdjust.adjdRefNbr, Equal<Light.ARInvoice.refNbr>,
					And<Light.ARAdjust.released, Equal<boolFalse>,
					And<Light.ARAdjust.voided, Equal<boolFalse>>>>>,
				LeftJoin<Light.CABankTranAdjustment, On<Light.CABankTranAdjustment.adjdDocType, Equal<Light.ARInvoice.docType>,
					And<Light.CABankTranAdjustment.adjdRefNbr, Equal<Light.ARInvoice.refNbr>,
					And<Light.CABankTranAdjustment.adjdModule, Equal<BatchModule.moduleAR>,
					And<Light.CABankTranAdjustment.released, Equal<boolFalse>>>>>,
				LeftJoin<Light.Branch, On<Light.Branch.branchID, Equal<Light.ARInvoice.branchID>>>>>>>,
					Where<Light.ARAdjust.adjgRefNbr, IsNull,
						And<Light.Branch.active, Equal<True>,
						And<Light.ARInvoice.openDoc, Equal<True>,
						And<Light.ARInvoice.released, Equal<True>,
						And<Light.ARInvoice.curyDocBal, NotEqual<decimal0>,
						And<Light.ARInvoice.curyID, Equal<Required<ARInvoice.curyID>>>>>>>>>(graph);

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
			{
				sel.WhereAnd<Where<Light.ARRegister.docType, Equal<ARDocType.prepaymentInvoice>,
							And<Light.ARRegister.pendingPayment, Equal<True>,
							Or<Light.ARRegister.docType, NotEqual<ARDocType.prepaymentInvoice>>>>>();
			}

			if (aDetail.PayeeBAccountID == null || aDetail.MultipleMatching == false)
			{
				if (aDetail.DrCr == CA.CADrCr.CADebit)
				{
					if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
					{
						sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.invoice>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.prepaymentInvoice>>>>();
					}
					else
					{
						sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.invoice>>>();
					}
				}
				else
				{
					sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.creditMemo>>>();
				}
			}
			else
			{
				if (aDetail.DrCr == CA.CADrCr.CADebit)
				{
					if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
					{
						sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.invoice>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.debitMemo>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.finCharge>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.prepaymentInvoice>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.creditMemo>>>>>>>();
					}
					else
					{
						sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.invoice>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.debitMemo>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.finCharge>,
							Or<Light.ARInvoice.docType, Equal<ARDocType.creditMemo>>>>>>();
					}
				}
				else
				{
					sel
						.WhereAnd<
						Where<Light.ARInvoice.docType, Equal<ARDocType.creditMemo>>>();
				}
			}

			if (aDetail.MultipleMatching == true)
			{
				bool hasCustomerOrCharge = !(aDetail.PayeeBAccountID == null && (aDetail.ChargeTypeID == null || aDetail.DrCr == aDetail.ChargeDrCr || aDetail.ChargeDrCr == null));
				if (aSettings.InvoiceFilterByDate == true)
				{
					Triplet<DateTime, DateTime, DateTime> tranDateRange = matchingService.GetInvoiceDateRangeForMatch(aDetail, aSettings);

					if (!hasCustomerOrCharge)
					{
						sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.ARInvoice.discDate, Less<Required<Light.ARInvoice.discDate>>,
											Or<Light.ARInvoice.discDate, IsNull>>,
									And<Light.ARInvoice.curyDocBal, LessEqual<Required<ARInvoice.curyDocBal>>,
									And<Where<Light.ARInvoice.dueDate, GreaterEqual<Required<ARInvoice.dueDate>>,
										And<Light.ARInvoice.dueDate, LessEqual<Required<ARInvoice.dueDate>>,
										Or<Light.ARInvoice.dueDate, IsNull>>>>>>,
								Or<Where<Light.ARInvoice.discDate, GreaterEqual<Required<Light.ARInvoice.discDate>>,
									And<Sub<Light.ARInvoice.curyDocBal, Light.ARInvoice.curyDiscBal>, LessEqual<Required<ARInvoice.curyDocBal>>,
									And<Light.ARInvoice.discDate, LessEqual<Required<ARInvoice.discDate>>>>>>>>();

						bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranAmount, tranDateRange.third });
					}
					else
					{
						sel.WhereAnd<
						Where2<
							Where<Light.ARInvoice.dueDate, GreaterEqual<Required<ARInvoice.dueDate>>,
								And<Light.ARInvoice.dueDate, LessEqual<Required<ARInvoice.dueDate>>,
								Or<Light.ARInvoice.dueDate, IsNull>>>,
							Or<Where<Light.ARInvoice.discDate, GreaterEqual<Required<Light.ARInvoice.discDate>>,
								And<Light.ARInvoice.discDate, LessEqual<Required<ARInvoice.discDate>>>>>>>();

						bqlParams.AddRange(new object[] { tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranDateRange.third });
					}
				}
				else
				{
					if (!hasCustomerOrCharge)
					{
						sel.WhereAnd<
							Where2<
								Where2<
									Where<Light.ARInvoice.discDate, Less<Required<Light.ARInvoice.discDate>>,
										Or<Light.ARInvoice.discDate, IsNull>>,
									And<Light.ARInvoice.curyDocBal, LessEqual<Required<ARInvoice.curyDocBal>>>>,
								Or<Where<Light.ARInvoice.discDate, GreaterEqual<Required<Light.ARInvoice.discDate>>,
									And<Sub<Light.ARInvoice.curyDocBal, Light.ARInvoice.curyDiscBal>, LessEqual<Required<ARInvoice.curyDocBal>>>>>>>();

						bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, aDetail.TranDate, tranAmount });
					}
				}
			}
			else
			{
				if (aSettings.InvoiceFilterByDate == true)
				{
					Triplet<DateTime, DateTime, DateTime> tranDateRange = matchingService.GetInvoiceDateRangeForMatch(aDetail, aSettings);

					sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.ARInvoice.discDate, Less<Required<ARInvoice.discDate>>,
											Or<Light.ARInvoice.discDate, IsNull>>,
									And<Light.ARInvoice.curyDocBal, Equal<Required<ARInvoice.curyDocBal>>,
									And<Where<Light.ARInvoice.dueDate, GreaterEqual<Required<ARInvoice.dueDate>>,
										And<Light.ARInvoice.dueDate, LessEqual<Required<ARInvoice.dueDate>>,
										Or<Light.ARInvoice.dueDate, IsNull>>>>>>,
								Or<Where<Light.ARInvoice.discDate, GreaterEqual<Required<ARInvoice.discDate>>,
									And<Sub<Light.ARInvoice.curyDocBal, ARInvoice.curyDiscBal>, Equal<Required<ARInvoice.curyDocBal>>,
									And<Light.ARInvoice.discDate, LessEqual<Required<ARInvoice.discDate>>>>>>>>();

					bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, tranDateRange.first, tranDateRange.second, aDetail.TranDate, tranAmount, tranDateRange.third });
				}
				else
				{
					sel.WhereAnd<
						Where2<
							Where2<
								Where<Light.ARInvoice.discDate, Less<Required<Light.ARInvoice.discDate>>,
											Or<Light.ARInvoice.discDate, IsNull>>,
									And<Light.ARInvoice.curyDocBal, Equal<Required<ARInvoice.curyDocBal>>>>,
								Or<Where<Light.ARInvoice.discDate, GreaterEqual<Required<Light.ARInvoice.discDate>>,
									And<Sub<Light.ARInvoice.curyDocBal, Light.ARInvoice.curyDiscBal>, Equal<Required<ARInvoice.curyDocBal>>>>>>>();

					bqlParams.AddRange(new object[] { aDetail.TranDate, tranAmount, aDetail.TranDate, tranAmount });
				}
			}

			if (aDetail.PayeeBAccountID != null)
			{
				sel.WhereAnd<
					Where<Light.ARInvoice.customerID,
						In2<Search<AR.Override.BAccount.bAccountID,
										Where<AR.Override.BAccount.bAccountID, Equal<Required<ARInvoice.customerID>>,
										Or<Where<AR.Override.BAccount.parentBAccountID, Equal<Required<ARInvoice.customerID>>,
											And<AR.Override.BAccount.consolidateToParent, Equal<True>>>>>>>>>();

				bqlParams.Add(aDetail.PayeeBAccountID);
				bqlParams.Add(aDetail.PayeeBAccountID);
			}

			CashAccount cashAcc = null;
			if (aSettings.InvoiceFilterByCashAccount == true)
			{
				cashAcc = CashAccount.PK.Find(graph, aDetail.CashAccountID);
				sel.WhereAnd<
					Where<Light.ARInvoice.cashAccountID,
							Equal<Required<Light.ARInvoice.cashAccountID>>,
						Or<Where<Light.ARInvoice.cashAccountID, IsNull,
							And<Light.ARInvoice.branchID, Equal<Required<Light.ARInvoice.branchID>>>>>>>();

				bqlParams.Add(aDetail.CashAccountID);
				bqlParams.Add(cashAcc.BranchID);
			}

			if (PXAccess.FeatureInstalled<FeaturesSet.interBranch>() == false)
			{
				cashAcc = cashAcc ?? CashAccount.PK.Find(graph, aDetail.CashAccountID);
				var organizationID = PXAccess.GetParentOrganizationID(cashAcc.BranchID);
				int[] childBranches = PXAccess.GetChildBranchIDs(organizationID);
				sel.WhereAnd<Where<Light.ARInvoice.branchID, In<Required<Light.ARInvoice.branchID>>>>();
				bqlParams.Add(childBranches);
			}

			return sel;
		}

		public virtual object FindInvoiceByInvoiceInfo<T>(T graph, CABankTran aRow, out string Module)	where T : PXGraph, ICABankTransactionsDataProvider
		{
			object res = null;
			Module = String.Empty;
			//ignore cases when there are more than 1 invoice found, for now
			if (aRow.DrCr == CA.CADrCr.CACredit)
			{
				PXResult<APInvoice, APAdjust, APPayment> invResultAP = graph.FindAPInvoiceByInvoiceInfo(aRow);
				if (invResultAP != null)
				{
					APInvoice invoiceToApply = invResultAP;
					APAdjust unreleasedAjustment = invResultAP;
					APPayment invoicePrepayment = invResultAP;
					var apSetup = (APSetup)graph.Caches[typeof(APSetup)].Current;

					if (invoiceToApply.Released == false && invoiceToApply.Prebooked == false)
					{
						throw new PXSetPropertyException(Messages.ApplicationInvoiceIsNotReleased, aRow.InvoiceInfo);
					}

					if (invoiceToApply.OpenDoc == false)
					{
						throw new PXSetPropertyException(Messages.APPaymentApplicationInvoiceIsClosed, aRow.InvoiceInfo);
					}

					if (apSetup.EarlyChecks == false && (invoiceToApply.DocDate > aRow.TranDate))
					{
						throw new PXSetPropertyException(Messages.APPaymentApplicationInvoiceDateIsGreaterThenPaymentDate, aRow.InvoiceInfo);
					}

					if (unreleasedAjustment != null && string.IsNullOrEmpty(unreleasedAjustment.AdjgRefNbr) == false)
					{
						throw new PXSetPropertyException(Messages.APPaymentApplicationInvoiceUnrealeasedApplicationExist, aRow.InvoiceInfo);
					}

					if (aRow.DrCr == CADrCr.CACredit && invoicePrepayment != null && string.IsNullOrEmpty(invoicePrepayment.RefNbr) == false)
					{
						throw new PXSetPropertyException(Messages.APPaymentApplicationInvoiceIsPartOfPrepaymentOrDebitAdjustment, aRow.InvoiceInfo);
					}

					res = invoiceToApply;

					Module = GL.BatchModule.AP;
				}
			}

			if (aRow.DrCr == CA.CADrCr.CADebit)
			{
				PXResult<ARInvoice, ARAdjust> invResultAR = graph.FindARInvoiceByInvoiceInfo(aRow);
				if (invResultAR != null)
				{
					ARInvoice invoiceToApply = invResultAR;
					ARAdjust unreleasedAjustment = invResultAR;
					if (invoiceToApply.Released == false)
					{
						throw new PXSetPropertyException(Messages.ApplicationInvoiceIsNotReleased, aRow.InvoiceInfo);
					}

					if (invoiceToApply.OpenDoc == false)
					{
						throw new PXSetPropertyException(Messages.ARPaymentApplicationInvoiceIsClosed, aRow.InvoiceInfo);
					}

					if (invoiceToApply.DocDate > aRow.TranDate)
					{
						throw new PXSetPropertyException(Messages.ARPaymentApplicationInvoiceDateIsGreaterThenPaymentDate, aRow.InvoiceInfo);
					}

					if (unreleasedAjustment != null && string.IsNullOrEmpty(unreleasedAjustment.AdjgRefNbr) == false)
					{
						throw new PXSetPropertyException(Messages.ARPaymentApplicationInvoiceUnrealeasedApplicationExist, aRow.InvoiceInfo);
					}

					res = invoiceToApply;

					Module = GL.BatchModule.AR;
				}
			}

			return res;
		}

		public decimal GetRefNbrCompareWeight(IMatchSettings aSettings)
		{
			var refNbrCompareWeight = aSettings.RefNbrCompareWeight ?? 0m;
			var dateCompareWeight = aSettings.DateCompareWeight ?? 0m;
			var payeeCompareWeight = aSettings.PayeeCompareWeight ?? 0m;
			var weightsSum = refNbrCompareWeight + dateCompareWeight + payeeCompareWeight;

			if (weightsSum == decimal.Zero)
			{
				return decimal.Zero;
			}

			return refNbrCompareWeight / weightsSum;
		}
	}
}
