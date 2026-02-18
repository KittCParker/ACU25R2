using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using System;
using CATranExt = PX.Objects.CA.BankStatementHelpers.CATranExt;
using IMatchSettings = PX.Objects.CA.BankStatementHelpers.IMatchSettings;

namespace PX.Objects.CA
{
	public interface ICABankTransactionsDataProvider
	{
		PXResultset<CATranExt> SearchForMatchingTransactions(CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool bestMatchOnly=false);
		PXResultset<CABatch> SearchForMatchingCABatches(CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool allowUnreleased);
		PXResultset<CABatchDetailOrigDocAggregate> SearchForMatchesInCABatches(string tranType, string batchNbr);
		bool SkipSearchForMatchesInCABatch(CATran caTran, string batchNbr);
		PXResultset<CABankTranMatch> SearchForTranMatchForCABatch(string batchNbr);

		PXResult<ARInvoice, ARAdjust> FindARInvoiceByInvoiceInfo(CABankTran aRow);
		PXResult<APInvoice, APAdjust, APPayment> FindAPInvoiceByInvoiceInfo(CABankTran aRow);
		string GetStatus(CATran tran);
		CashAccount GetCashAccount(int? cashAccountID);
	}
}
