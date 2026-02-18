using System;

using PX.Data;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.SO2PO
{
	/// <summary>
	/// A base abstract class for synchronizing sales orders and purchase demands.
	/// </summary>
	/// <typeparam name="TGraph">A <see cref="PXGraph"/> type.</typeparam>
	public abstract class SO2POSyncBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		private PXCache<SOOrder> _soOrderCache;
		public PXCache<SOOrder> SOOrderCache => _soOrderCache ??= Base.Caches<SOOrder>();

		private PXCache<SOLine4> _soLineCache;
		public PXCache<SOLine4> SOLineCache => _soLineCache ??= Base.Caches<SOLine4>();

		private PXCache<SOLineSplit> _soSplitCache;
		public PXCache<SOLineSplit> SOSplitCache => _soSplitCache ??= Base.Caches<SOLineSplit>();

		private PXCache<INItemPlan> _planCache;
		public PXCache<INItemPlan> PlanCache => _planCache ??= Base.Caches<INItemPlan>(ensurePersistence: true);
		// make INItemPlan persistent only on demand, since ItemPlan extensions rely on presence of this cache (see their Initialize method)

		public override void Initialize()
		{
			base.Initialize();
			Base.EnsureCachePersistence<SOOrder>();
			Base.EnsureCachePersistence<SOLine4>();
			Base.EnsureCachePersistence<SOLineSplit>();
		}


		protected void UpdateSchedulesFromCompletedPO(SOLineSplit parentSchedule, INItemPlan demand, bool cancelDropShip = false)
		{
			using SimpleScope tempEventHandler = new(
				() => Base.FieldDefaulting.AddAbstractHandler<SOLineSplit, SOLineSplit.locationID, int>(CancelLocationDefaulting),
				() => Base.FieldDefaulting.RemoveAbstractHandler<SOLineSplit, SOLineSplit.locationID, int>(CancelLocationDefaulting));
			static void CancelLocationDefaulting(AbstractEvents.IFieldDefaulting<SOLineSplit, IBqlField, int?> e)
			{
				if (e.Row != null && e.Row.RequireLocation != true)
				{
					e.NewValue = null;
					e.Cancel = true;
				}
			}

			SOLineSplit newschedule = PXCache<SOLineSplit>.CreateCopy(parentSchedule);

			ClearScheduleReferences(ref newschedule);

			newschedule.LotSerialNbr = demand.LotSerialNbr;
			newschedule.SiteID = demand.SiteID;

			decimal? processedBaseQty = parentSchedule.POSource == INReplenishmentSource.DropShipToOrder
				? parentSchedule.BaseShippedQty
				: parentSchedule.BaseReceivedQty;
			newschedule.BaseQty = parentSchedule.BaseQty - parentSchedule.BaseQtyOnOrders - processedBaseQty;
			newschedule.Qty = INUnitAttribute.ConvertFromBase(SOSplitCache, newschedule.InventoryID, newschedule.UOM, (decimal)newschedule.BaseQty, INPrecision.QUANTITY);
			newschedule.BaseReceivedQty = 0m;
			newschedule.ReceivedQty = 0m;
			newschedule.BaseShippedQty = 0m;
			newschedule.ShippedQty = 0m;
			newschedule.QtyOnOrders = 0m;

			SOLine line = PXParentAttribute.SelectParent<SOLine>(SOSplitCache, parentSchedule);
			bool isSpecialOrder = line.IsSpecialOrder == true;

			if (cancelDropShip)
			{
				newschedule.POCreate = true;
				newschedule.POSource = INReplenishmentSource.DropShipToOrder;
			}
			else if (isSpecialOrder)
			{
				newschedule.POCreate = true;
				newschedule.POSource = INReplenishmentSource.PurchaseToOrder;
			}

			//creating new plan
			INItemPlan newPlan = null;
			if (SOOrderCache.Rows.Current?.Behavior == SOBehavior.BL)
			{
				if (parentSchedule.Completed != true)
				{
					parentSchedule.Qty -= newschedule.Qty;
					SOSplitCache.Update(parentSchedule);
				}
			}
			else
			{
				newPlan = PXCache<INItemPlan>.CreateCopy(demand);
				newPlan.PlanType = cancelDropShip ? demand.PlanType
					: isSpecialOrder ? INPlanConstants.Plan66
					: (SOOrderCache.Rows.Current?.Hold == true)
						? INPlanConstants.Plan69
						: INPlanConstants.Plan60;
				newPlan.PlanID = null;
				newPlan.SupplyPlanID = null;
				newPlan.DemandPlanID = null;
				newPlan.PlanQty = newschedule.BaseQty;
				newPlan.VendorID = cancelDropShip || isSpecialOrder ? demand.VendorID : null;
				newPlan.VendorLocationID = cancelDropShip || isSpecialOrder ? demand.VendorLocationID : null;
				newPlan.FixedSource = cancelDropShip || isSpecialOrder
					? INReplenishmentSource.Purchased
					: INReplenishmentSource.None;
				newPlan = PlanCache.Insert(newPlan);
			}

			newschedule.PlanID = newPlan?.PlanID;
			newschedule = SOSplitCache.Insert(newschedule);

			BreakupSplitByUom(newschedule, newPlan);
		}

		protected void ClearScheduleReferences(ref SOLineSplit schedule)
		{
			schedule.ParentSplitLineNbr = schedule.SplitLineNbr;
			schedule.SplitLineNbr = null;
			schedule.Completed = false;
			schedule.PlanID = null;

			schedule.ClearPOFlags();
			schedule.ClearPOReferences();
			schedule.POSource = INReplenishmentSource.None;

			schedule.ClearSOReferences();

			schedule.RefNoteID = null;
		}

		protected void BreakupSplitByUom(SOLineSplit split, INItemPlan plan = null)
		{
			if (split.Qty % 1m == 0m || split.Behavior == SOBehavior.BL)
				return;

			var item = InventoryItem.PK.Find(Base, split.InventoryID);
			if (item?.DecimalSalesUnit != false || string.Equals(item.BaseUnit, split.UOM, StringComparison.OrdinalIgnoreCase))
				return;

			var salesUnit = INUnit.UK.ByInventory.Find(Base, split.InventoryID, split.UOM);
			if (salesUnit?.UnitMultDiv != MultDiv.Multiply || salesUnit.UnitRate <= 1m)
				return;

			var copySplit = PXCache<SOLineSplit>.CreateCopy(split);
			decimal intQty = Math.Floor(split.Qty ?? 0m);
			if (intQty == 0m)
			{
				copySplit.Qty = copySplit.BaseQty;
				copySplit.UOM = item.BaseUnit;
				split = SOSplitCache.Update(copySplit);
			}
			else
			{
				var newSplit = PXCache<SOLineSplit>.CreateCopy(split);
				plan ??= INItemPlan.PK.Find(Base, split.PlanID, PKFindOptions.IncludeDirty);

				copySplit.Qty = intQty;
				split = SOSplitCache.Update(copySplit);

				plan.PlanQty = split.BaseQty;
				plan = PlanCache.Update(plan);

				newSplit.SplitLineNbr = null;
				newSplit.BaseQty -= split.BaseQty;
				newSplit.Qty = newSplit.BaseQty;
				newSplit.UOM = item.BaseUnit;
				var newPlan = PXCache<INItemPlan>.CreateCopy(plan);

				newPlan.PlanID = null;
				newPlan.PlanQty = newSplit.BaseQty;
				newPlan = PlanCache.Insert(newPlan);

				newSplit.PlanID = newPlan.PlanID;
				newSplit = SOSplitCache.Update(newSplit);
			}
		}
	}
}
