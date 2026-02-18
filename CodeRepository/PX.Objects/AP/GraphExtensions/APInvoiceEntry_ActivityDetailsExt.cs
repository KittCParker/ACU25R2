using System;
using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AP
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class APInvoiceEntry_ActivityDetailsExt : ActivityDetailsExt<APInvoiceEntry, APInvoice, APInvoice.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Vendor, Where<Vendor.bAccountID, Equal<Current<APInvoice.vendorID>>>>);
	}
}
