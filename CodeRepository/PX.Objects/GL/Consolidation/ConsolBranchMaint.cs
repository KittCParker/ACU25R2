using PX.Data;
using PX.Objects.GL.DAC;

namespace PX.Objects.GL.Consolidation
{
	public class ConsolBranchMaint : PXGraph<ConsolBranchMaint>
	{
		public PXSelectJoin<Branch,
						InnerJoin<Organization,
							On<Organization.organizationID, Equal<Branch.organizationID>,
								And<Organization.organizationType, Equal<OrganizationTypes.withBranchesBalancing>>>,
						InnerJoin<Ledger,
							On<Ledger.ledgerID, Equal<Branch.ledgerID>>>>,
						Where<Ledger.consolAllowed, Equal<True>,
							Or<Ledger.balanceType, Equal<LedgerBalanceType.actual>>>> BranchRecords;

		public ConsolBranchMaint()
		{
		}
	}
}
