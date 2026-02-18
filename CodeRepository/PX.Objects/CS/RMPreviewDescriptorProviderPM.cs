using PX.Data;
using PX.CS;
using static PX.CS.RMPreviewAttribute;
using System.Runtime.InteropServices.WindowsRuntime;

namespace PX.Objects.CS
{
	public abstract class RMPreviewDescriptorProviderPMExt<TGraph> : RMPreviewDescriptorProviderExt<TGraph>
		where TGraph : PXGraph
	{
		public delegate PreviewItemDescriptor[] GetPreviewDescriptionDelegate();
		public static PreviewItemDescriptor[] GetPreviewDescriptionStatic()
		{
			var descriptor = new PreviewItemDescriptor[] {
				new PreviewItemDescriptor(Messages.AccountGroup, nameof(RMDataSourcePM.StartAccountGroup), nameof(RMDataSourcePM.EndAccountGroup)),
				new PreviewItemDescriptor(Messages.Project, nameof(RMDataSourcePM.StartProject), nameof(RMDataSourcePM.EndProject)),
				new PreviewItemDescriptor(Messages.ProjectTask, nameof(RMDataSourcePM.StartProjectTask), nameof(RMDataSourcePM.EndProjectTask)),
				new PreviewItemDescriptor(Messages.Inventory, nameof(RMDataSourcePM.StartInventory), nameof(RMDataSourcePM.EndInventory)),
					new PreviewItemDescriptor(Messages.AmountType, nameof(RMDataSource.AmountType)),
				};
			return descriptor;
		}
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RMColumnSetPreviewDescriptorProviderPM : RMPreviewDescriptorProviderPMExt<RMColumnSetMaint>
	{
		public override PreviewItemDescriptor[] GetPreviewDescription(string reportType, PreviewItemDescriptor[] description)
		{
			if (reportType != "PM" || description != null)
			{
				return description;
			}
			return GetPreviewDescriptionStatic();
		}
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RMRowSetPreviewDescriptorProviderPM : RMPreviewDescriptorProviderPMExt<RMRowSetMaint>
	{
		public override PreviewItemDescriptor[] GetPreviewDescription(string reportType, PreviewItemDescriptor[] description)
		{
			if (reportType != "PM" || description != null)
			{
				return description;
			}
			return GetPreviewDescriptionStatic();
		}
	}
}
