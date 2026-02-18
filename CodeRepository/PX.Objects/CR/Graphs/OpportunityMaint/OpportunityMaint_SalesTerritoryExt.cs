using PX.CS.Contracts.Interfaces;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.OpportunityMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class OpportunityMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					OpportunityMaint,
					CROpportunity,
					CROpportunity.opportunityAddressID,
					CROpportunity.overrideSalesTerritory,
					CROpportunity.salesTerritoryID,
					CRAddress,
					CRAddress.addressID,
					CRAddress.countryID,
					CRAddress.state>
	{
		public static bool IsActive() => IsExtensionActive();

		protected override IAddressBase CurrentAddress => Base.Opportunity_Address.SelectSingle();
	}
}
