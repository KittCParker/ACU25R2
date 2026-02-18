using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AP
{
	public class VendorMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					VendorMaint,
					Vendor,
					Vendor.defAddressID,
					Vendor.overrideSalesTerritory,
					Vendor.salesTerritoryID,
					Address,
					Address.addressID,
					Address.countryID,
					Address.state>
	{
		public static bool IsActive() => IsExtensionActive();

		protected override IAddressBase CurrentAddress => Base.GetExtension<VendorMaint.DefContactAddressExt>()?.DefAddress?.SelectSingle();

		protected override void AssignDefaultSalesTerritory(IAddressBase address)
		{
			base.AssignDefaultSalesTerritory(address);

			if (address is Address addr && addr.AddressID > 0)
			{
				var vendor = Base.CurrentVendor.SelectSingle();

				if (vendor == null || addr.AddressID != vendor.DefAddressID)
					return;

				var salesTerritoryID = GetSalesTerritory(address);
				UpdateRelatedContacts(vendor.DefContactID, addr.AddressID, salesTerritoryID);
			}
		}
	}
}