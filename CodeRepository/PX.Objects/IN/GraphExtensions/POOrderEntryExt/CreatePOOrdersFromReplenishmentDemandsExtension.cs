using System;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POOrderEntryExt;

namespace PX.Objects.IN.GraphExtensions.POOrderEntryExt
{
	/// <summary>
	/// An extension of the <see cref="CreatePOOrdersFromDemandsExtension"/> graph extension.
	/// This extension customizes the behavior of the purchase order creation process to support
	/// replenishment demands.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CreatePOOrdersFromReplenishmentDemandsExtension : PXGraphExtension<CreatePOOrdersFromDemandsExtension, POOrderEntry>
	{
		[PXMergeAttributes(Method = MergeMethod.Append), PXDefault]
		protected void _(Events.CacheAttached<INReplenishmentLine.pOType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append), PXDBDefault(typeof(POOrder.orderNbr))]
		protected void _(Events.CacheAttached<INReplenishmentLine.pONbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append), PXDefault]
		protected void _(Events.CacheAttached<INReplenishmentLine.pOLineNbr> e) { }

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FillNewPOLineFromDemand(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POLine FillNewPOLineFromDemand(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_FillNewPOLineFromDemand)
		{
			poLine = base_FillNewPOLineFromDemand(poLine, demand, demandSource);

			if (demand.PlanType == INPlanConstants.Plan90)
				poLine.LineType = POLineType.GoodsForReplenishment;

			return poLine;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.LinkPOLineToSource(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POLine LinkPOLineToSource(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_LinkPOLineToSource)
		{
			poLine = base_LinkPOLineToSource(poLine, demand, demandSource);

			if (demand.PlanType == INPlanConstants.Plan90)
				poLine = LinkPOLineToReplenishmentLine(poLine, demand, demandSource);

			return poLine;
		}

		protected virtual POLine LinkPOLineToReplenishmentLine(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			if (demand.OrderQty != demand.PlanUnitQty)
			{
				INItemPlan actDemand = INItemPlan.PK.Find(Base, demand);
				INItemPlan newDemand = PXCache<INItemPlan>.CreateCopy(actDemand);

				newDemand.PlanID = null;
				newDemand.PlanQty = demand.PlanUnitQty - demand.OrderQty;

				if (demand.UnitMultDiv == MultDiv.Multiply)
					newDemand.PlanQty *= demand.UnitRate;
				else
					newDemand.PlanQty /= demand.UnitRate;

				var demandCache = Base.Caches<INItemPlan>();
				demandCache.Insert(newDemand);
				demandCache.RaiseRowDeleted(demand);
				demand.PlanQty = actDemand.PlanQty - newDemand.PlanQty;
				demandCache.RaiseRowInserted(demand);
			}

			Base.Replenihment.Current = Base.Replenihment.Search<INReplenishmentOrder.noteID>(demand.RefNoteID);
			if (Base.Replenihment.Current != null)
			{
				INReplenishmentLine replenishmentLine =
					PXCache<INReplenishmentLine>.CreateCopy(
						Base.ReplenishmentLines.Insert(new INReplenishmentLine()));

				replenishmentLine.POType = poLine.OrderType;
				replenishmentLine.PONbr = Base.Document.Current.OrderNbr;
				replenishmentLine.POLineNbr = poLine.LineNbr;

				replenishmentLine.InventoryID = poLine.InventoryID;
				replenishmentLine.SubItemID = poLine.SubItemID;
				replenishmentLine.UOM = poLine.UOM;
				replenishmentLine.VendorID = poLine.VendorID;
				replenishmentLine.VendorLocationID = poLine.VendorLocationID;
				replenishmentLine.Qty = poLine.OrderQty;
				replenishmentLine.SiteID = demand.POSiteID;
				replenishmentLine.PlanID = demand.PlanID;

				Base.ReplenishmentLines.Update(replenishmentLine);
				Base.Caches<INItemPlan>().Delete(demand);
			}

			return poLine;
		}
	}
}
