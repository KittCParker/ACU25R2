using PX.Data;
using PX.Objects.PM.Project.Overview;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public abstract class ProjectEntrySharedComponent<TProjectGraph> : PXGraphExtension<TProjectGraph>
		where TProjectGraph : ProjectEntryBase<TProjectGraph>
	{
	}

	public abstract class ProjectEntryExtension : ProjectEntrySharedComponent<ProjectEntry>
	{
	}

	// TODO: consider moving PXOverride-hooks to terminal extensions to avoid combining c# override and PXOverride
	public abstract class ProjectOverviewExtension: ProjectEntrySharedComponent<ProjectOverview>
	{
		/// Overrides <seealso cref="ProjectOverview.GetExtraRestrictions"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual IEnumerable<Restriction> GetExtraRestrictions() => Enumerable.Empty<Restriction>();

		/// Overrides <seealso cref="ProjectOverview.GetExtraTreeViewNodes"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual IEnumerable<NavigationTreeViewNode> GetExtraTreeViewNodes() => Enumerable.Empty<NavigationTreeViewNode>();

		/// Overrides <seealso cref="ProjectOverview.GetExtraScorecards"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual IEnumerable<ScorecardState> GetExtraScorecards() => Enumerable.Empty<ScorecardState>();
	}
}
