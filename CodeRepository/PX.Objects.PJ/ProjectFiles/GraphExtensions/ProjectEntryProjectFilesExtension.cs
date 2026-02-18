#nullable enable

using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM.ProjectFiles.FileEntryForms;
using PX.Objects.PM.ProjectFiles.ProjectEntities;

namespace PX.Objects.PM.ProjectFiles.GraphExtensions
{
	public abstract class ProjectEntryProjectFilesExtensionBase<TProjectGraph> : PXGraphExtension<TProjectGraph>
		where TProjectGraph : ProjectEntryBase<TProjectGraph>
	{
		public PXAction<PMProject> manageFiles = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void ManageFiles()
		{
			var graph = PXGraph.CreateInstance<ProjectFilesEntry>();
			var filter = graph.Filter.Current;
			filter.ProjectID = Base.Project.Current.ContractID;
			graph.Filter.Update(filter);
			graph.Filter.Cache.IsDirty = false;
			var feedFilter = graph.FeedFilter.Current;
			feedFilter.IsHeaderShown = false;
			feedFilter.LinkType = PMLinkTypeID.Project;
			graph.FeedFilter.Update(feedFilter);
			graph.FeedFilter.Cache.IsDirty = false;
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
		}
	}

	public class ProjectEntryProjectFilesExtension : ProjectEntryProjectFilesExtensionBase<ProjectEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();
	}

	public class ProjectOverviewProjectFilesExtension : ProjectEntryProjectFilesExtensionBase<ProjectOverview>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();
	}
}
