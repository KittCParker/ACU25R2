using PX.Data;
using PX.Objects.CS;
using System;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SOOrderEntry_ActivityDetailsExt : ActivityDetailsExt<SOOrderEntry, SOOrder, SOOrder.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(SOOrder.customerID);
		public override Type GetContactIDCommand() => typeof(SOOrder.contactID);

		public override Type GetEmailMessageTarget() => typeof(Select<SOShippingContact, Where<SOShippingContact.contactID, Equal<Current<SOOrder.shipContactID>>>>);
	}
}
