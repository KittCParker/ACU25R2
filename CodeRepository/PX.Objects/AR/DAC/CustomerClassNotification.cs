using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{	
	public class CustomerContactType : NotificationContactType
	{
        /// <summary>
        /// Defines a list of the possible ContactType for the AR Customer <br/>
        /// Namely: Primary, Billing, Shipping, Employee <br/>
        /// Mostly, this attribute serves as a container <br/>
        /// </summary>		
		public class ClassListAttribute : PXStringListAttribute
		{
			public ClassListAttribute()
				: base(new string[] { Primary, Billing, Shipping, Employee },
							 new string[] { CR.Messages.AccountEmail, Messages.Billing, CR.Messages.AccountLocationEmail, EP.Messages.Employee })
			{
			}
		}
		public new class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(new string[] { Primary, Billing, Shipping, Employee, Contact },
							 new string[] { CR.Messages.AccountEmail, Messages.Billing, CR.Messages.AccountLocationEmail, EP.Messages.Employee, CR.Messages.Contact })
			{
			}
		}
	}
}
