using PX.Data;
using PX.Objects.GL.DAC;

namespace PX.Objects.GL.Consolidation
{
	public class ConsolOrganizationMaint : PXGraph<ConsolOrganizationMaint>
	{
		public PXSelectJoin<Organization,
						InnerJoin<OrganizationLedgerLink,
							On<Organization.organizationID, Equal<OrganizationLedgerLink.organizationID>>,
						InnerJoin<Ledger,
							On<Ledger.ledgerID, Equal<OrganizationLedgerLink.ledgerID>,
							And<Where<Ledger.consolAllowed, Equal<True>>>>>>> OrganizationRecords;

		public ConsolOrganizationMaint()
		{
		}
	}
}
