using PX.Data;
using System;
using PX.Objects.CR.Extensions;
using PX.Objects.AP;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class POOrderEntry_ActivityDetailsExt : ActivityDetailsExt<POOrderEntry, POOrder, POOrder.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Vendor, Where<Vendor.bAccountID, Equal<Current<POOrder.vendorID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<PORemitContact, Where<PORemitContact.contactID, Equal<Current<POOrder.remitContactID>>>>);
	}
}
