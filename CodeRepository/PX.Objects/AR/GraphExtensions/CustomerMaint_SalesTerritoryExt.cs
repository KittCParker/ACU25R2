using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AR
{
	public class CustomerMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					CustomerMaint,
					Customer,
					Customer.defAddressID,
					Customer.overrideSalesTerritory,
					Customer.salesTerritoryID,
					Address,
					Address.addressID,
					Address.countryID,
					Address.state>
	{
		public static bool IsActive() => IsExtensionActive();

		protected override IAddressBase CurrentAddress => Base.GetExtension<CustomerMaint.DefContactAddressExt>()?.DefAddress?.SelectSingle();

		protected override void AssignDefaultSalesTerritory(IAddressBase address)
		{
			base.AssignDefaultSalesTerritory(address);

			if (address is Address addr && addr.AddressID > 0)
			{
				var customer = Base.CurrentCustomer.SelectSingle();

				if (customer == null || addr.AddressID != customer.DefAddressID)
					return;

				var salesTerritoryID = GetSalesTerritory(address);
				UpdateRelatedContacts(customer.DefContactID, addr.AddressID, salesTerritoryID);
			}
		}
	}
}