using System;
using System.Linq;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Handles the Allocation of Production orders - The manufactured item
	/// </summary>
	public class AMProdItemSplitPlan<TGraph> : ItemPlan<TGraph, AMProdItem, AMProdItemSplit>
		where TGraph : PXGraph
	{
		public override INItemPlan DefaultValues(INItemPlan planRow, AMProdItemSplit splitRow)
		{
			if (!string.IsNullOrWhiteSpace(splitRow.LotSerialNbr) && InventoryHelper.IsLotSerialTempAssigned(splitRow))
			{
				// Wait for split persisting to correctly set the defaulting LotSerialNbr
				return null;
			}

			var parent = GetParentProdItem(splitRow);
			planRow.InventoryID = splitRow.InventoryID;
			planRow.SubItemID = splitRow.SubItemID;
			planRow.SiteID = splitRow.SiteID;
			planRow.LocationID = splitRow.LocationID;
			planRow.LotSerialNbr = splitRow.LotSerialNbr;
			planRow.UOM = splitRow.UOM;
			planRow.CostCenterID = parent?.CostCenterID == null ? CostCenter.FreeStock : parent.CostCenterID;
			// Covers late evaluation to QtyRemaining which impacts allocations
			var qtyRemaining = PXFormulaAttribute.Evaluate<AMProdItemSplit.baseQtyRemaining>(ItemPlanSourceCache, splitRow) as decimal?;
			planRow.PlanQty = qtyRemaining;

			if (splitRow.StatusID == ProductionOrderStatus.Closed || splitRow.StatusID == ProductionOrderStatus.Cancel)
			{
				planRow.PlanQty = 0m;
			}

			planRow.Hold = parent?.Hold ?? false;
			planRow.PlanDate = parent?.EndDate ?? splitRow?.TranDate;
			if (parent != null)
			{
				planRow.PlanType = GetPlanType(parent, planRow.Hold.GetValueOrDefault());
				planRow.BAccountID = parent.CustomerID;
				planRow.RefNoteID = parent.NoteID;
				planRow.DemandPlanID = parent.DemandPlanID;
			}

			if (planRow.RefNoteID == Guid.Empty)
			{
				planRow.RefNoteID = null;
			}

			return string.IsNullOrEmpty(planRow.PlanType) || planRow.PlanQty.GetValueOrDefault() == 0 ? null : planRow;
		}

		/// <summary>
		/// Get Supply Type of Prod Item
		/// </summary>
		/// <param name="parent">Production Order Item</param>
		/// <param name="hold">Flag that indicates whether the production order is on hold or not</param>
		/// <returns></returns>
		protected virtual string GetPlanType(AMProdItem parent, bool hold)
		{
			return IsProdItemStateCompleted(parent) ? null : GetProdItemPlanType(parent, hold);
		}

		protected virtual bool IsProdItemStateCompleted(AMProdItem parent)
			=> parent == null || parent.Canceled == true || parent.Closed == true || parent.Completed == true;

		/// <inheritdoc cref="GetPlanType(AMProdItem, bool)"/>
		public static string GetProdItemPlanType(AMProdItem parent, bool hold)
		{
			if (parent.Function == OrderTypeFunction.Disassemble)
			{
				return hold || !parent.Released.GetValueOrDefault() ? INPlanConstants.PlanM5 : INPlanConstants.PlanM6;
			}

			switch (parent.SupplyType)
			{
				case ProductionSupplyType.Inventory:
					return hold || parent.Released == false ? INPlanConstants.PlanM1 : INPlanConstants.PlanM2;
				case ProductionSupplyType.Production:
					return hold || parent.Released == false ? INPlanConstants.PlanMB : INPlanConstants.PlanMC;
				case ProductionSupplyType.SalesOrder:
					return hold || parent.Released == false ? INPlanConstants.PlanMD : INPlanConstants.PlanME;
			}

			return null;
		}

		protected virtual AMProdItem GetParentProdItem(AMProdItemSplit split)
		{
			var parent = (AMProdItem)PXParentAttribute.SelectParent(ItemPlanSourceCache, split, typeof(AMProdItem));
			if (parent == null)
			{
				// During insert persist of lot/serial tracked items with preassigned true the AMProdItem will have the ProductionNbr set where the split does not yet have
				// it set so we need to grab in cache the best we can for that correct item
				parent = (AMProdItem)Base.Caches[typeof(AMProdItem)].Current ?? Base.Caches[typeof(AMProdItem)].Cached.RowCast<AMProdItem>()
					.Where(r => r.OrderType == split?.OrderType && r.InventoryID == split?.InventoryID).FirstOrDefault();
			}
			return parent;
		}
	}
}
