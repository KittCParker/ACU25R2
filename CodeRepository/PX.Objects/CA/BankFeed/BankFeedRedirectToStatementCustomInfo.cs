using PX.Data;
using System.Collections.Generic;

namespace PX.Objects.CA.BankFeed
{
	class BankFeedRedirectToStatementCustomInfo : IPXCustomInfo
	{
		private readonly Dictionary<int, string> _lastUpdatedStatements;
		public BankFeedRedirectToStatementCustomInfo(Dictionary<int, string> lastUpdatedStatements)
		{
			_lastUpdatedStatements = lastUpdatedStatements;
		}

		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			var importGraph = graph as CABankTransactionsImport;
			if (importGraph == null) return;

			var currentHeader = importGraph.Header.Current;
			if (currentHeader == null || currentHeader.CashAccountID == null || status != PXLongRunStatus.Completed) return;

			var cashAccount = currentHeader.CashAccountID.Value;
			if (_lastUpdatedStatements != null && _lastUpdatedStatements.ContainsKey(cashAccount))
			{
				var headerRefNbr = _lastUpdatedStatements[cashAccount];
				if (headerRefNbr != null && currentHeader.RefNbr != headerRefNbr)
				{
					importGraph.Clear();
					CABankTranHeader header = PXSelect<CABankTranHeader,
						Where<CABankTranHeader.refNbr, Equal<Required<CABankTranHeader.refNbr>>>>.SelectSingleBound(graph, null, headerRefNbr);
					
					importGraph.Header.Current = header;
					throw new PXRedirectRequiredException(importGraph, string.Empty);
				}
			}
		}
	}
}
