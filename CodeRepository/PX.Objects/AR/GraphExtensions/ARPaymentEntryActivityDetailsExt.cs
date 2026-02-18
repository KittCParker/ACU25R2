using System;

using PX.Data;
using PX.Objects.PM;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ARPaymentEntryActivityDetailsExt : PMActivityDetailsExt<ARPaymentEntry, ARPayment, ARPayment.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<ARPayment.customerID>>>>);
	}
}
