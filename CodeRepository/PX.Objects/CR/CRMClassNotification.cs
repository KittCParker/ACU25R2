using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CR
{
    public class CRMContactType : NotificationContactType
    {
        public class ClassListAttribute : PXStringListAttribute
        {
            public ClassListAttribute()
                : base(new string[] { Primary, Employee, Contact, Shipping },
                             new string[] { CR.Messages.AccountEmail, EP.Messages.Employee, CR.Messages.Contact, CR.Messages.AccountLocationEmail })
            {
            }
        }
        public new class ListAttribute : PXStringListAttribute
        {
            public ListAttribute()
                : base(new string[] { Primary, Employee, Contact, Shipping },
                             new string[] { CR.Messages.AccountEmail, EP.Messages.Employee, CR.Messages.Contact, CR.Messages.AccountLocationEmail })
            {
            }
        }
    }
}
