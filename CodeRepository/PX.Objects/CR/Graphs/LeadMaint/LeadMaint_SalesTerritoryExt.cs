using PX.CS.Contracts.Interfaces;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.LeadMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class LeadMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					LeadMaint,
					CRLead,
					CRLead.defAddressID,
					CRLead.overrideSalesTerritory,
					CRLead.salesTerritoryID,
					Address,
					Address.addressID,
					Address.countryID,
					Address.state>
	{
		public static bool IsActive() => IsExtensionActive();

		protected override IAddressBase CurrentAddress => Base.AddressCurrent.SelectSingle();

		protected override void AssignDefaultSalesTerritory(IAddressBase address)
		{
			base.AssignDefaultSalesTerritory(address);

			var lead = Base.LeadCurrent.SelectSingle();
			var salesTerritoryID = GetSalesTerritory(address);

			if (address is Address addr && addr.AddressID > 0)
			{
				UpdateRelatedContacts(lead.ContactID, addr.AddressID, salesTerritoryID);
				UpdateRelatedBAccount(addr.AddressID, salesTerritoryID);
			}

			if (lead?.RefContactID != null)
			{
				var leadExt = Base.GetExtension<LeadMaint.UpdateRelatedContactInfoFromLeadGraphExt>();

				foreach (Address relAddr in
							leadExt.RefContactRelatedAddresses
							.Select(lead.RefContactID, lead.RefContactID, lead.RefContactID))
				{
					UpdateRelatedContacts(lead.ContactID, relAddr.AddressID, salesTerritoryID);
					UpdateRelatedBAccount(relAddr.AddressID, salesTerritoryID);
				}
			}
			else if (lead?.BAccountID != null)
			{
				var leadExt = Base.GetExtension<LeadMaint.UpdateRelatedContactInfoFromLeadGraphExt>();

				foreach (Address relAddr in
							leadExt.BAccountRelatedAddresses
							.Select(lead.BAccountID, lead.BAccountID))
				{
					UpdateRelatedContacts(lead.ContactID, relAddr.AddressID, salesTerritoryID);
					UpdateRelatedBAccount(relAddr.AddressID, salesTerritoryID);
				}
			}
		}
	}
}
