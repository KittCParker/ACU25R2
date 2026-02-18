using System;
using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ARDunningLetterUpdate_ActivityDetailsExt : ActivityDetailsExt<ARDunningLetterUpdate, Customer, Customer.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<ARDunningLetter.bAccountID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<ARContact, Where<ARContact.contactID, Equal<Current<Customer.defBillContactID>>>>);
	}
}
