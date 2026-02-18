using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.ContactMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ContactMaint_SalesTerritoryExt :
			SalesTerritoryExt<
					ContactMaint,
					Contact,
					Contact.defAddressID,
					Contact.overrideSalesTerritory,
					Contact.salesTerritoryID,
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

			if (address is Address addr && addr.AddressID > 0)
			{
				Contact contact = Base.Contact.Current ?? PXSelect<
							Contact,
						Where<
							Contact.defAddressID, Equal<@P.AsInt>,
							And<Contact.contactType, Equal<ContactTypesAttribute.person>>>>
					.Select(Base, addr.AddressID);

				if (contact == null)
					return;

				var salesTerritoryID = GetSalesTerritory(address);
				UpdateRelatedContacts(contact.ContactID, addr.AddressID, salesTerritoryID);
				UpdateRelatedBAccount(addr.AddressID, salesTerritoryID);

				var contactExt = Base.GetExtension<ContactMaint.UpdateRelatedContactInfoFromContactGraphExt>();

				foreach (Address relAddr in
							contactExt.ContactRelatedAddresses
							.Select(contact.ContactID))
				{
					UpdateRelatedContacts(contact.ContactID, relAddr.AddressID, salesTerritoryID);
					UpdateRelatedBAccount(relAddr.AddressID, salesTerritoryID);
				}
			}
		}
	}
}
