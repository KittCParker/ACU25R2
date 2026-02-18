using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM.DAC;
using PX.Web.UI;

namespace PX.Objects.PM
{
	public class ProjectInventoryTransferProcess : PXGraph<ProjectInventoryTransferProcess>
	{
		public PXFilter<ProjectInventoryTransferFilter> Filter;

		[PXFilterable]
		public SelectFrom<ProjectInventoryStatus>
			.Where<Brackets<ProjectInventoryTransferFilter.projectID.FromCurrent.IsNull.Or<ProjectInventoryTransferFilter.projectID.FromCurrent.IsEqual<ProjectInventoryStatus.projectID>>>
				.And<Brackets<ProjectInventoryTransferFilter.projectTaskID.FromCurrent.IsNull.Or<ProjectInventoryTransferFilter.projectTaskID.FromCurrent.IsEqual<ProjectInventoryStatus.taskID>>>>
				.And<Brackets<ProjectInventoryTransferFilter.inventoryID.FromCurrent.IsNull.Or<ProjectInventoryTransferFilter.inventoryID.FromCurrent.IsEqual<ProjectInventoryStatus.inventoryID>>>>>
			.ProcessingView.FilteredBy<ProjectInventoryTransferFilter> Items;

		public ProjectInventoryTransferProcess()
		{
			Items.SetSelected<ProjectInventoryStatus.selected>();
			Items.SetProcessDelegate(delegate(List<ProjectInventoryStatus> list)
			{
				TransferProjectsInventory(list);
			});
		}

		public virtual void _(Events.RowSelected<ProjectInventoryTransferFilter> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (e.Row.DisableProjectSelection == true)
			{
				PXUIFieldAttribute.SetEnabled<ProjectInventoryTransferFilter.projectID>(Filter.Cache, Filter.Current, false);
				var project = new SelectFrom<PMProject>.Where<
						PMProject.contractID.IsEqual<ProjectInventoryTransferFilter.projectID.FromCurrent>>.View(this)
					.SelectSingle();
				PXUIFieldAttribute.SetVisible<ProjectInventoryStatus.totalCost>(Items.Cache, null, project?.AccountingMode == ProjectAccountingModes.ProjectSpecific);
			}
		}

		public static void TransferProjectsInventory(List<ProjectInventoryStatus> projectsInventoryItemsToTransfer)
		{
			var projectInventoryBySiteId = projectsInventoryItemsToTransfer.GroupBy(i => i.SiteID);
			foreach (var siteProjectsInventory in projectInventoryBySiteId)
			{
				try
				{
					var transferGraph = CreateInstance<INTransferEntry>();
					var register = transferGraph.transfer.Insert();
					register.SiteID = siteProjectsInventory.Key;
					register.ToSiteID = siteProjectsInventory.Key;
					register.TranDesc = Messages.TransferToFreeStock;
					transferGraph.transfer.Update(register);

					var invalidLines = new HashSet<ProjectInventoryStatus>();
					var isTransferEmpty = true;

					foreach (var projectInventory in siteProjectsInventory)
					{
						var location = INLocation.PK.Find(transferGraph, projectInventory.LocationID);
						if (location.TransfersValid != true)
						{
							PXProcessing<ProjectInventoryStatus>.SetError(
								projectsInventoryItemsToTransfer.IndexOf(projectInventory),
								PXMessages.LocalizeFormatNoPrefixNLA(Messages.TransferToInvalidLocation,
									location.LocationCD));
							invalidLines.Add(projectInventory);
							continue;
						}

						var tran = transferGraph.transactions.Insert();
						try
						{
							tran.InventoryID = projectInventory.InventoryID;

							tran.LocationID = projectInventory.LocationID;
							tran.ToLocationID = projectInventory.LocationID;

							tran.CostLayerType = projectInventory.CostLayerType;
							tran.ToCostLayerType = CostLayerType.Normal;

							tran.InventorySource = InventorySourceType.ProjectStock;
							tran.ToInventorySource = InventorySourceType.FreeStock;

							tran.ProjectID = projectInventory.ProjectID;
							tran.ToProjectID = ProjectDefaultAttribute.NonProject();
							tran.TaskID = projectInventory.TaskID;
							tran.ToTaskID = null;

							tran.Qty = projectInventory.QtyOnHand;

							transferGraph.transactions.Update(tran);

							isTransferEmpty = false;
						}
						catch (Exception ex)
						{
							PXProcessing<ProjectInventoryStatus>.SetError(
								projectsInventoryItemsToTransfer.IndexOf(projectInventory), ex);
							invalidLines.Add(projectInventory);
							transferGraph.transactions.Delete(tran);
						}
					}

					if (isTransferEmpty)
					{
						continue;
					}

					transferGraph.Save.Press();
					transferGraph.releaseFromHold.Press();
					transferGraph.release.Press();

					foreach (var projectInventory in siteProjectsInventory.Except(invalidLines))
					{
						PXProcessing<ProjectInventoryStatus>.SetInfo(
							projectsInventoryItemsToTransfer.IndexOf(projectInventory),
							PXMessages.LocalizeFormatNoPrefixNLA(Messages.TransferCreated,
								transferGraph.transfer.Current.RefNbr));
					}
				}
				catch (Exception ex)
				{
					foreach (var projectInventory in siteProjectsInventory)
					{
						PXProcessing<ProjectInventoryStatus>.SetError(
							projectsInventoryItemsToTransfer.IndexOf(projectInventory), ex);
					}
				}
			}
		}

		#region Actions

		public PXCancel<ProjectInventoryTransferFilter> Cancel;

		public PXAction<ProjectInventoryStatus> ViewInventoryItem;

		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewInventoryItem(PXAdapter adapter)
		{
			if (Items.Current != null)
			{
				InventoryItemMaint graph = PXGraph.CreateInstance<InventoryItemMaint>();
				InventoryItem invItem = graph.Item.Search<InventoryItem.inventoryID>(Items.Current.InventoryID);
				if (invItem != null)
				{
					graph.Item.Current = invItem;
					throw new PXRedirectRequiredException(graph, true, string.Empty)
						{ Mode = PXBaseRedirectException.WindowMode.NewWindow };
				}
			}

			return adapter.Get();
		}

		public PXAction<ProjectInventoryStatus> ViewProject;

		[PXUIField(DisplayName = Messages.ViewProject, MapEnableRights = PXCacheRights.Select,
			MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewProject(PXAdapter adapter)
		{
			if (Items.Current != null)
			{
				ProjectAccountingService.NavigateToProjectScreen(Items.Current.ProjectID);
			}

			return adapter.Get();
		}

		#endregion
	}

	[PXHidden]
	[Serializable]
	public class ProjectInventoryTransferFilter : PXBqlTable, IBqlTable
	{
		#region ProjectID

		public abstract class projectID : BqlInt.Field<projectID>
		{
		}

		[Project(typeof(Where<PMProject.baseType.IsEqual<CT.CTPRType.project>
			.And<PMProject.nonProject.IsEqual<False>>
			.And<PMProject.isActive.IsEqual<True>>
			.And<Brackets<PMProject.accountingMode.IsEqual<ProjectAccountingModes.projectSpecific>.Or<
				PMProject.accountingMode.IsEqual<ProjectAccountingModes.valuated>>>>>))]
		public virtual int? ProjectID { get; set; }

		#endregion

		#region ProjectTaskID

		public abstract class projectTaskID : BqlInt.Field<projectTaskID>
		{
		}

		[ProjectTask(typeof(projectID))] public virtual int? ProjectTaskID { get; set; }

		#endregion

		#region InventoryID

		public abstract class inventoryID : BqlInt.Field<inventoryID>
		{
		}

		[StockItem] public virtual int? InventoryID { get; set; }

		#endregion

		#region DisableProjectSelection

		public abstract class disableProjectSelection : BqlInt.Field<disableProjectSelection>
		{
		}

		[PXDBBool] [PXDefault(false)] public virtual bool? DisableProjectSelection { get; set; }

		#endregion
	}

	[PXHidden]
	[PXProjection(typeof(SelectFrom<INLocationStatusByCostCenter>
		.InnerJoin<INCostCenter>.On<INCostCenter.costCenterID.IsEqual<INLocationStatusByCostCenter.costCenterID>>
		.InnerJoin<PMProject>.On<INCostCenter.projectID.IsEqual<PMProject.contractID>>
		.LeftJoin<PMItemCostStatusByCostCenter>.On<PMItemCostStatusByCostCenter.costCenterID.IsEqual<
				INCostCenter.costCenterID>
			.And<PMItemCostStatusByCostCenter.inventoryID.IsEqual<INLocationStatusByCostCenter.inventoryID>>
			.And<PMProject.accountingMode.IsEqual<ProjectAccountingModes.projectSpecific>>>
		.Where<INLocationStatusByCostCenter.qtyOnHand.IsGreater<Zero>>))]
	[Serializable]
	public class ProjectInventoryStatus : PXBqlTable, IBqlTable
	{
		#region Selected

		public abstract class selected : BqlBool.Field<selected>
		{
		}

		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }

		#endregion

		#region CostCenterID

		public abstract class costCenterID : BqlInt.Field<costCenterID>
		{
		}

		[PXDBInt(IsKey = true, BqlField = typeof(INCostCenter.costCenterID))]
		public virtual int? CostCenterID { get; set; }

		#endregion

		#region CostLayerType

		public abstract class costLayerType : BqlString.Field<costLayerType>
		{
		}

		[PXDBString(BqlField = typeof(INCostCenter.costLayerType))]
		[CostLayerType.List]
		[PXUIField(DisplayName = "Cost Layer Type")]
		public virtual string CostLayerType { get; set; }

		#endregion

		#region SiteID

		public abstract class siteID : BqlInt.Field<siteID>
		{
		}

		[Site(IsKey = true, BqlField = typeof(INLocationStatusByCostCenter.siteID))]
		public virtual int? SiteID { get; set; }

		#endregion

		#region LocationID

		public abstract class locationID : BqlInt.Field<locationID>
		{
		}

		[Location(typeof(siteID), IsKey = true, BqlField = typeof(INLocationStatusByCostCenter.locationID))]
		public virtual int? LocationID { get; set; }

		#endregion

		#region ProjectID

		public abstract class projectID : BqlInt.Field<projectID>
		{
		}

		[Project(typeof(Where<PMProject.baseType.IsEqual<CT.CTPRType.project>>),
			BqlField = typeof(PMProject.contractID))]
		public virtual int? ProjectID { get; set; }

		#endregion

		#region TaskID

		public abstract class taskID : BqlInt.Field<taskID>
		{
		}

		[ProjectTask(typeof(projectID), BqlField = typeof(INCostCenter.taskID))]
		public virtual int? TaskID { get; set; }

		#endregion

		#region AccountingMode

		public new abstract class accountingMode : BqlString.Field<accountingMode>
		{
		}

		[PXDBString(1, BqlField = typeof(PMProject.accountingMode))]
		[ProjectAccountingModes.List]
		public string AccountingMode { get; set; }

		#endregion

		#region InventoryID

		public abstract class inventoryID : BqlInt.Field<inventoryID>
		{
		}

		[StockItem(IsKey = true, BqlField = typeof(INLocationStatusByCostCenter.inventoryID))]
		public virtual int? InventoryID { get; set; }

		#endregion

		#region QtyOnHand

		public abstract class qtyOnHand : BqlDecimal.Field<qtyOnHand>
		{
		}

		[PXDBQuantity(BqlField = typeof(INLocationStatusByCostCenter.qtyOnHand))]
		[PXUIField(DisplayName = "Total Qty. On Hand")]
		public virtual decimal? QtyOnHand { get; set; }

		#endregion

		#region UnitCost

		public abstract class unitCost : BqlDecimal.Field<unitCost>
		{
		}

		[PXPriceCost]
		[PXDBCalced(
			typeof(Switch<Case<Where<PMItemCostStatusByCostCenter.qtyOnHand.IsGreater<Zero>>,
				Div<PMItemCostStatusByCostCenter.totalCost, PMItemCostStatusByCostCenter.qtyOnHand>>, decimal0>),
			typeof(decimal?))]
		public virtual decimal? UnitCost { get; set; }

		#endregion

		#region TotalCost

		public abstract class totalCost : BqlDecimal.Field<totalCost>
		{
		}

		[PXPriceCost]
		[PXUIField(DisplayName = "Total Cost")]
		[PXFormula(
			typeof(Switch<Case<Where<accountingMode.IsEqual<ProjectAccountingModes.projectSpecific>>,
				Mult<unitCost, qtyOnHand>>, Null>))]
		public virtual decimal? TotalCost { get; set; }

		#endregion
	}
}
