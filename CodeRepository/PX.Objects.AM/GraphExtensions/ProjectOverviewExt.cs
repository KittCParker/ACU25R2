using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.PM;
using PX.Objects.PM.Project.Overview;
using System.Collections;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.AM.GraphExtensions
{
	public class ProjectOverviewExt : ProjectEntryAMExtensionBase<ProjectOverview>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
		}

		[PXFilterable]
		public SelectFrom<AMProdItem>.Where<AMProdItem.projectID.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<AMProdItem.prodOrdID.Desc>.View ProductionOrders;

		public PXAction<PMProject> openProductionOrders;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProductionOrders(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProductionOrders,
				DataViewFilter.Create<AMProdItem, AMProdItem.projectID>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<AMProdItem> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			createProdOrder.SetEnabled(!Base.IsNewProject() && Base.ProjectHasOneOfTheStatuses(ProjectStatus.Active));
		}
	}
}
