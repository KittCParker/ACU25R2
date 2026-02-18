#nullable enable

using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.PJ.DrawingLogs.PJ.Graphs;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.PhotoLogs.PJ.Graphs;

namespace PX.Objects.PM.ProjectFiles.GraphExtensions
{
	public abstract class CustomTagExtension<TGraph, TTagTield> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TTagTield : BqlString.Field<TTagTield>
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visibility), PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<TTagTield> _) {}
	}

	public class DrawingLogEntryCustomTagExtension
		: CustomTagExtension<DrawingLogEntry, UploadFileRevisionWithTags.tags>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}

	public class PhotoLogEntryCustomTagExtension : CustomTagExtension<PhotoLogEntry, Photo.tags>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}

	public class PhotoEntryCustomTagExtension : CustomTagExtension<PhotoEntry, Photo.tags>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}
}
