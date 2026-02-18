using PX.Data;
using System;
using PX.Objects.CR.Extensions;
using PX.Objects.AP;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class POReceiptEntry_ActivityDetailsExt : ActivityDetailsExt<POReceiptEntry, POReceipt, POReceipt.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Vendor, Where<Vendor.bAccountID, Equal<Current<POReceipt.vendorID>>>>);
	}
}
