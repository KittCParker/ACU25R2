using System.Collections;
using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;

namespace PX.Objects.PM.GraphExtensions
{
	public class ProjectEntry_InventoryTransferExt: PXGraphExtension<ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();
		}

		#region Actions

		public PXAction<PMProject> transferInventory;

		[PXUIField(
			DisplayName = Messages.TransferProjectInventoryToFreeStock,
			MapEnableRights = PXCacheRights.Update,
			MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable TransferInventory(PXAdapter adapter)
		{
			var transferGraph = PXGraph.CreateInstance<ProjectInventoryTransferProcess>();
			var filter = transferGraph.Filter.Insert();
			filter.ProjectID = this.Base.Project.Current?.ProjectID;
			filter.DisableProjectSelection = true;

			throw new PXRedirectRequiredException(transferGraph, true, string.Empty);
		}

		#endregion
	}

	public class ProjectEntry_InventoryTransferExt_Workflow : PXGraphExtension<ProjectEntry_Workflow, ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectEntry, PMProject>());

		protected static void Configure(WorkflowContext<ProjectEntry, PMProject> context)
		{

			var conditions = new
			{
				TrackedByLocation = context.Conditions
					.FromBql<PMProject.accountingMode.IsEqual<ProjectAccountingModes.linked>>(),
				NotVisibleInIN = context.Conditions.FromBql<PMProject.visibleInIN.IsEqual<False>>(),
			}.AutoNameConditions();
			var inventoryCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Inventory,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Inventory));
			context.UpdateScreenConfigurationFor(screen =>
				screen
					.UpdateDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Update<ProjectStatus.active>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntry_InventoryTransferExt>(g => g.transferInventory);
									});
							});
						}))
					.WithCategories(categories =>
					{
						categories.Add(inventoryCategory);
						categories.Update(ToolbarCategory.ActionCategoryNames.Inventory, category => category.PlaceAfter(context.Categories.Get(ToolbarCategory.ActionCategoryNames.Commitments)));
					})
					.WithActions(actions =>
					{
						actions.Add<ProjectEntry_InventoryTransferExt>(g => g.transferInventory,
							c => c.InFolder(context.Categories.Get(ToolbarCategory.ActionCategoryNames.Inventory)).IsDisabledWhen(conditions.TrackedByLocation).IsHiddenWhen(conditions.NotVisibleInIN));
					}));
		}
	}
}
