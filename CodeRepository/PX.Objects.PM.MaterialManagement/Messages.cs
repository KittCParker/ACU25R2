using PX.Common;

namespace PX.Objects.PM.MaterialManagement
{
    [PXLocalizable(Messages.Prefix)]
    public static partial class Messages
    {
        public const string Prefix = "PM.MaterialManagement Error";
        public const string SpecificProjectNotSupported = "Only projects tracked by quantity can be split. Select a non-project code (X) or a project that has Inventory Tracking set to Track by Project Quantity on the Projects (PM301000) form.";
		
	}
}
