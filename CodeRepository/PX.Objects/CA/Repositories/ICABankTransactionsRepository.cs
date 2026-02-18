using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using System;
using CATranExt = PX.Objects.CA.BankStatementHelpers.CATranExt;
using IMatchSettings = PX.Objects.CA.BankStatementHelpers.IMatchSettings;
using System.Collections.Generic;

namespace PX.Objects.CA.Repositories
{
	public interface ICABankTransactionsRepository
	{
		PXResultset<CATranExt> SearchForMatchingTransactions(PXGraph graph, CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool bestMatchOnly = false);
		PXResultset<CABatch> SearchForMatchingCABatches(PXGraph graph, CABankTran aDetail, IMatchSettings aSettings, Pair<DateTime, DateTime> tranDateRange, string curyID, bool allowUnreleased);
		PXResultset<CABatchDetailOrigDocAggregate> SearchForMatchesInCABatches(PXGraph graph, string tranType, string batchNbr);
		PXResultset<CABankTranMatch> SearchForTranMatchForCABatch(PXGraph graph, string batchNbr);

		PXResult<ARInvoice, ARAdjust> FindARInvoiceByInvoiceInfo(PXGraph graph, CABankTran aRow);
		PXResult<APInvoice, APAdjust, APPayment> FindAPInvoiceByInvoiceInfo(PXGraph graph, CABankTran aRow);
		object FindInvoiceByInvoiceInfo<T>(T graph, CABankTran aRow, out string Module) where T : PXGraph, ICABankTransactionsDataProvider;

		PXSelectBase<Light.APInvoice> CreateAPInvoiceQuery(PXGraph graph, CABankTran aDetail, CashAccount cashAccount, decimal? tranAmount, out List<object> bqlParams);
		PXSelectBase<Light.ARInvoice> CreateARInvoiceQuery(PXGraph graph, CABankTran aDetail, CashAccount cashAccount, decimal? tranAmount, out List<object> bqlParams);
	}
}
