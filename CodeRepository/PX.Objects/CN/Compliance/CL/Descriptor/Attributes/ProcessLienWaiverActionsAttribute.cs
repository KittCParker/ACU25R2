using PX.Data;

namespace PX.Objects.CN.Compliance.CL.Descriptor.Attributes
{
    public class ProcessLienWaiverActionsAttribute : PXStringListAttribute
    {
        public const string EmailLienWaiver = "Email Lien Waivers";
        public const string PrintLienWaiver = "Print Lien Waivers";
        public const string SetAsFinal = "Set as Final";

        private static readonly string[] ProcessLienWaiverActions =
        {
            EmailLienWaiver,
            PrintLienWaiver,
            SetAsFinal,
        };

        public ProcessLienWaiverActionsAttribute()
            : base(ProcessLienWaiverActions, ProcessLienWaiverActions)
        {
        }
    }
}
