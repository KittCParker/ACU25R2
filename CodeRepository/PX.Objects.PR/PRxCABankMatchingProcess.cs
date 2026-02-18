using PX.Data;
using PX.Objects.CA;
using PX.Objects.CA.BankStatementHelpers;
using PX.Objects.CS;
using PX.Objects.GL;
using System;
using IMatchSettings = PX.Objects.CA.BankStatementHelpers.IMatchSettings;

namespace PX.Objects.PR
{
	public class PRxCABankMatchingProcess : PXGraphExtension<CABankMatchingProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		/// Overrides <seealso cref="CABankMatchingProcess.SearchForMatchingTransactions(CABankTran, IMatchSettings, AP.Pair{DateTime, DateTime}, string, bool)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public PXResultset<CATranExt> SearchForMatchingTransactions(CABankTran aDetail, IMatchSettings aSettings, PX.Objects.AP.Pair<DateTime, DateTime> tranDateRange, string curyID, bool bestMatchOnly = false)
		{
			return Base.CABankTransactionsRepository.SearchForMatchingTransactions(Base, aDetail, aSettings, tranDateRange, curyID, bestMatchOnly);
		}

		/// Overrides <seealso cref="CABankMatchingProcess.SearchForMatchingCABatches(CABankTran, IMatchSettings, AP.Pair{DateTime, DateTime}, string, bool)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public PXResultset<CABatch> SearchForMatchingCABatches(CABankTran aDetail, IMatchSettings aSettings, PX.Objects.AP.Pair<DateTime, DateTime> tranDateRange, string curyID, bool allowUnreleased)
		{
			return Base.CABankTransactionsRepository.SearchForMatchingCABatches(Base, aDetail, aSettings, tranDateRange, curyID, allowUnreleased);
		}

		/// Overrides <seealso cref="CABankMatchingProcess.SearchForMatchesInCABatches(string, string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public PXResultset<CABatchDetailOrigDocAggregate> SearchForMatchesInCABatches(string tranType, string batchNbr)
		{
			return PXSelectJoin<CABatchDetailOrigDocAggregate,
					InnerJoin<CATran, On<CATran.origModule, Equal<CABatchDetailOrigDocAggregate.origModule>,
						And<CATran.origTranType, Equal<CABatchDetailOrigDocAggregate.origDocType>,
						And<CATran.origRefNbr, Equal<CABatchDetailOrigDocAggregate.origRefNbr>,
						And<CATran.isPaymentChargeTran, Equal<False>>>>>,
					InnerJoin<CABankTranMatch, On<CABankTranMatch.cATranID, Equal<CATran.tranID>,
						And<CABankTranMatch.tranType, Equal<Required<CABankTran.tranType>>>>,
					LeftJoin<PRDirectDepositSplit, On<PRDirectDepositSplit.docType, Equal<CABatchDetailOrigDocAggregate.origDocType>,
							And<PRDirectDepositSplit.refNbr, Equal<CABatchDetailOrigDocAggregate.origRefNbr>,
							And<Where<PRDirectDepositSplit.caTranID, Equal<CATran.tranID>,
											And<PRDirectDepositSplit.lineNbr, Equal<CABatchDetailOrigDocAggregate.origLineNbr>,
											Or<CABatchDetailOrigDocAggregate.origLineNbr, Equal<CABatchDetailOrigDocAggregate.origLineNbr.defaultValue>>>>>>>>>>,
					Where<CABatchDetailOrigDocAggregate.batchNbr, Equal<Required<CABatch.batchNbr>>>>.Select(Base, tranType, batchNbr);
		}

		public delegate bool SkipSearchForMatchesInCABatchDelegate(CATran caTran, string batchNbr);
		/// Overrides <seealso cref="CABankMatchingProcess.SkipSearchForMatchesInCABatch(CATran, string)"/>
		[PXOverride]
		public bool SkipSearchForMatchesInCABatch(CATran caTran, string batchNbr,
			SkipSearchForMatchesInCABatchDelegate base_SkipSearchForMatchesInCABatch) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (caTran.OrigModule == BatchModule.PR)
			{
				CABatch batch = CABatch.PK.Find(Base, batchNbr);
				PaymentMethod paymentMethod = PaymentMethod.PK.Find(Base, batch.PaymentMethodID);
				PRxPaymentMethod paymentMethodExt = PXCache<PaymentMethod>.GetExtension<PRxPaymentMethod>(paymentMethod);

				return paymentMethodExt.PRPrintChecks == true;
			}

			return base_SkipSearchForMatchesInCABatch(caTran, batchNbr);
		}

		/// Overrides <seealso cref="CABankMatchingProcess.SearchForTranMatchForCABatch(string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public PXResultset<CABankTranMatch> SearchForTranMatchForCABatch(string batchNbr)
		{
			return PXSelect<CABankTranMatch,
					Where<CABankTranMatch.docRefNbr, Equal<Required<CABankTranMatch.docRefNbr>>,
					And<CABankTranMatch.docType, Equal<CATranType.cABatch>>>>.Select(Base, batchNbr);
		}
	}
}
