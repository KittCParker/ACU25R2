using System;
using PX.Data;
using PX.Objects.PM;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ARInvoiceEntry_ActivityDetailsExt : PMActivityDetailsExt<ARInvoiceEntry, ARInvoice, ARInvoice.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<ARInvoice.customerID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<ARContact, Where<ARContact.contactID, Equal<Current<ARInvoice.billContactID>>>>);
	}
}
