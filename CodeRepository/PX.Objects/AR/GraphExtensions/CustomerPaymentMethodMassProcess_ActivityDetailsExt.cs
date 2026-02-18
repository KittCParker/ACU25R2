using System;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CustomerPaymentMethodMassProcess_ActivityDetailsExt : ActivityDetailsExt<CustomerPaymentMethodMassProcess, CustomerPaymentMethod, CustomerPaymentMethod.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(Select<Customer, Where<Customer.bAccountID, Equal<Current<CustomerPaymentMethod.bAccountID>>>>);

		public override Type GetEmailMessageTarget() => typeof(Select<Contact, Where<Contact.contactID, Equal<Current<CustomerPaymentMethod.billContactID>>>>);
	}
}
