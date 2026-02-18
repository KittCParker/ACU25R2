using PX.Data;
using PX.Objects.IN;
using PX.Data.BQL.Fluent;
using System.Collections;
using static PX.Objects.PM.DataViewHelper;
using PX.Objects.PM.DAC;

namespace PX.Objects.PM.Project.Overview
{
	/// <summary>
	/// The 'Project Inventory' section on the PM301500 screen.
	/// </summary>
	public class ProjectInventoryExt : ProjectOverviewExtension
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Total Qty. On Hand")]
		protected virtual void _(Events.CacheAttached<INLocationStatusByCostCenter.qtyOnHand> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Location ID")]
		protected virtual void _(Events.CacheAttached<INLocation.locationCD> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Cost Layer Type")]
		protected virtual void _(Events.CacheAttached<INCostCenter.costLayerType> e) { }

		[PXFilterable]
		public SelectFrom<IN.InventoryItem>.View ProjectInventory;
		public virtual IEnumerable projectInventory()
		{
			var data = Base.GetGenericInquiryDataDictionary(
				GenericInquiryScreens.ProjectInventory,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Base.Project.Current.ContractCD));

			foreach (var records in data)
			{
				var costStatus = new INCostStatus();
				costStatus.TotalCost = records.GetGenericResultValue<decimal>(nameof(PMItemCostStatusByCostCenter));

				yield return new PXResult<IN.InventoryItem, INSite, INLocation, INLocationStatusByCostCenter, PMTask, INCostCenter, INCostStatus>(
					records.GetValue<IN.InventoryItem>(),
					records.GetValue<INSite>(),
					records.GetValue<INLocation>(),
					records.GetValue<INLocationStatusByCostCenter>(),
					records.GetValue<PMTask>(),
					records.GetValue<INCostCenter>(),
					costStatus);
			}
		}

		[PXHidden]
		public SelectFrom<INSite>.View InSites;

		[PXHidden]
		public SelectFrom<INLocation>.View InLocations;

		[PXHidden]
		public SelectFrom<INLocationStatusByCostCenter>.View InLocationStatusByCostCenters;

		[PXHidden]
		public SelectFrom<PMTask>.View ProjectTasks;

		[PXHidden]
		public SelectFrom<INCostCenter>.View InCostCenters;

		[PXHidden]
		public SelectFrom<INCostStatus>.View InCostStatus;

		public PXAction<PMProject> openProjectInventory;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenProjectInventory(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectInventory,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<IN.InventoryItem> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}
	}
}
