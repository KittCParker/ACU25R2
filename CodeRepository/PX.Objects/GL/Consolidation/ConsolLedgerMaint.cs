using PX.Data;

namespace PX.Objects.GL.Consolidation
{
	public class ConsolLedgerMaint : PXGraph<ConsolLedgerMaint>
	{
		public PXSelect<Ledger, Where<Ledger.consolAllowed, Equal<True>>, OrderBy<Asc<Ledger.ledgerCD>>> LedgerRecords;

		public ConsolLedgerMaint()
		{
		}
	}
}
