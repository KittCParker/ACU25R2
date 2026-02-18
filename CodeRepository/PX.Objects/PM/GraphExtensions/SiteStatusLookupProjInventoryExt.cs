using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM.CacheExtensions;

namespace PX.Objects.PM
{
	public class SiteStatusLookupProjInventoryExt : INSiteStatusLookupExt<INIssueEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();

		protected override bool IsAddItemEnabled(INRegister doc) => LSSelect.AllowDelete;

		protected override void _(Events.RowSelected<INSiteStatusSelected> e)
		{
			base._(e);

			PXCache filterCache = Base.Caches<INSiteStatusFilter>();
			var siteStatusFilterExt = filterCache?.GetExtension<INSiteStatusFilterExt>(filterCache.Current);

			bool projInfoVisible = siteStatusFilterExt?.ProjectInformation == true;
			PXUIFieldAttribute.SetVisible<INSiteStatusSelectedExt.inventorySource>(e.Cache, null, projInfoVisible);
			PXUIFieldAttribute.SetVisible<INSiteStatusSelectedExt.projectID>(e.Cache, null, projInfoVisible);
			PXUIFieldAttribute.SetVisible<INSiteStatusSelectedExt.taskID>(e.Cache, null, projInfoVisible);
		}

		protected override INTran InitTran(INTran newTran, INSiteStatusSelected siteStatus)
		{
			INTran tran = base.InitTran(newTran, siteStatus);
			
			var siteStatusSelectedExt = siteStatus.GetExtension<INSiteStatusSelectedExt>();

			if (siteStatusSelectedExt?.ProjectID == null)
				return tran;

			tran.ProjectID =  siteStatusSelectedExt.ProjectID;
			tran.TaskID =  siteStatusSelectedExt.TaskID;
			tran.InventorySource = siteStatusSelectedExt.InventorySource;

			return tran;
		}

		protected override PXView CreateItemInfoView()
		{
			PXCache filterCache = Base.Caches<INSiteStatusFilter>();
			INSiteStatusFilter filter = filterCache.Current as INSiteStatusFilter;
			var siteStatusFilterExt = filterCache.GetExtension<INSiteStatusFilterExt>(filter);

			if (siteStatusFilterExt?.ProjectInformation != true)
				return base.CreateItemInfoView();

			BqlCommand command = new SelectFrom<INSiteStatusSelected>
			.Where<INSiteStatusSelected.costCenterID.IsNull.
				Or<INSiteStatusSelected.costCenterID.IsEqual<CostCenter.freeStock>>.
					Or<INSiteStatusSelectedExt.costLayerType.IsEqual<CostLayerType.normal>.
						Or<INSiteStatusSelectedExt.costLayerType.IsEqual<CostLayerType.project>>>>()
			.WhereAnd(CreateWhere());

			return new LookupView(Base, command);
		}
	}
}
