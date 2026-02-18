using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.PM;
using PX.Objects.PM.ChangeRequest;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ChangeRequestEntry_ActivityDetailsExt : PMActivityDetailsExt<ChangeRequestEntry, PMChangeRequest, PMChangeRequest.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<PMChangeRequest.customerID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select2<Contact,
			InnerJoin<Customer,
				On<Customer.bAccountID, Equal<Contact.bAccountID>,
				And<Customer.defContactID, Equal<Contact.contactID>>>>,
			Where<
				Customer.bAccountID, Equal<Current<PMChangeOrder.customerID>>>>);
	}
}
