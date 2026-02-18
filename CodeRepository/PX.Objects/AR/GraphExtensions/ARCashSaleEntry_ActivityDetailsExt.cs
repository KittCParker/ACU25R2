using System;
using PX.Data;
using PX.Objects.AR.Standalone;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ARCashSaleEntry_ActivityDetailsExt : ActivityDetailsExt<ARCashSaleEntry, ARCashSale, ARCashSale.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<ARCashSale.customerID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<ARContact, Where<ARContact.contactID, Equal<Current<ARCashSale.billContactID>>>>);
	}
}
