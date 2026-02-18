#nullable enable

using PX.Data;
using PX.Data.Wiki.Tags;
using PX.SM;
using PX.Objects.CS;

namespace PX.Objects.PM.ProjectFiles.GraphExtensions
{
	public class WikiFileMaintenanceExtension : PXGraphExtension<WikiFileMaintenance>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		// Acuminator disable once PX1041 NameConventionEventsInGraphsAndGraphExtensions [AC-271270]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		[PXCustomizeBaseAttribute(typeof(TagsSelectorAttribute), nameof(TagsSelectorAttribute.IsActive), true)]
		public void UploadFileWithIDSelector_Tags_CacheAttached(PXCache sender) {}
	}
}
