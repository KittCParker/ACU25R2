using PX.CS.Contracts.Interfaces;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.BusinessAccountMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class BusinessAccountMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					BusinessAccountMaint,
					BAccount,
					BAccount.defAddressID,
					BAccount.overrideSalesTerritory,
					BAccount.salesTerritoryID,
					Address,
					Address.addressID,
					Address.countryID,
					Address.state>
	{
		public static bool IsActive() => IsExtensionActive();

		protected override IAddressBase CurrentAddress => Base.GetExtension<BusinessAccountMaint.DefContactAddressExt>()?.DefAddress?.SelectSingle();

		protected override void AssignDefaultSalesTerritory(IAddressBase address)
		{
			base.AssignDefaultSalesTerritory(address);

			if (address is Address addr && addr.AddressID > 0)
			{
				var account = Base.CurrentBAccount.SelectSingle();

				if (account == null || addr.AddressID != account.DefAddressID)
					return;

				var salesTerritoryID = GetSalesTerritory(address);
				UpdateRelatedContacts(account.DefContactID, addr.AddressID, salesTerritoryID);

				var accuntExt = Base.GetExtension<BusinessAccountMaint.UpdateRelatedContactInfoFromAccountGraphExt>();

				foreach (Address relAddr in
							accuntExt.BAccountRelatedAddresses
							.Select(account.BAccountID))
				{
					UpdateRelatedContacts(account.DefContactID, relAddr.AddressID, salesTerritoryID);
				}
			}
		}
	}
}
