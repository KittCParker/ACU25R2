using System;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AP
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class VendorMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<VendorMaint_ActivityDetailsExt, VendorMaint, VendorR> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class VendorMaint_ActivityDetailsExt : ActivityDetailsExt<VendorMaint, VendorR>
	{
		public override Type GetLinkConditionClause() => typeof(Where<CRPMTimeActivity.bAccountID, Equal<Current<VendorR.bAccountID>>>);

		public override Type GetBAccountIDCommand() => typeof(Vendor.bAccountID);

		public override string GetCustomMailTo()
		{
			var current = Base.BAccount.Current;
			if (current == null)
				return null;

			var contact = Contact.PK.Find(Base, current.DefContactID);

			return
				!string.IsNullOrWhiteSpace(contact?.EMail)
					? PXDBEmailAttribute.FormatAddressesWithSingleDisplayName(contact.EMail, contact.DisplayName)
					: null;
		}
	}
}
