using PX.Data;
using PX.Objects.AR;
using System;
using PX.Objects.CR.Extensions;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SOShipmentEntry_ActivityDetailsExt : ActivityDetailsExt<SOShipmentEntry, SOShipment, SOShipment.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<SOShipment.customerID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<SOShipmentContact, Where<SOShipmentContact.contactID, Equal<Current<SOShipment.shipContactID>>>>);
	}
}
