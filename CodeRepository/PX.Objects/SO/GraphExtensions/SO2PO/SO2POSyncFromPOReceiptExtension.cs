using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.BQLConstants;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;

namespace PX.Objects.SO.GraphExtensions.SO2PO
{
	/// <summary>
	/// A generic extension that extends the abstract <see cref="SO2POSyncBase{TGraph}"/> graph extension.
	/// It handles synchronization between purchase receipts and sales orders.
	/// </summary>
	/// <typeparam name="TGraph">A <see cref="PXGraph"/> type.</typeparam>
	public class SO2POSyncFromPOReceiptExtension<TGraph> : SO2POSyncBase<TGraph>
		where TGraph : PXGraph
	{
		public virtual void Process((string Type, string Nbr) poReceiptKey, IEnumerable<PXResult<INItemPlan, INPlanType>> poDemands)
		{
			POReceipt correctionReceipt = null;
			if (poReceiptKey.Nbr != null && poDemands.Any())
			{
				correctionReceipt =
					SelectFrom<POReceipt>.
					Where<
						POReceipt.receiptNbr.IsEqual<POReceipt.receiptNbr.AsOptional>.
						And<POReceipt.receiptType.IsEqual<POReceipt.receiptType.AsOptional>>.
						And<POReceipt.origReceiptNbr.IsNotNull>>.
					View.SelectSingleBound(Base, null, new[] { poReceiptKey.Nbr, poReceiptKey.Type });
			}

			List<SOLineSplit> splitsToDeletePlanID = new();
			List<SOLineSplit> insertedSchedules = new();
			List<INItemPlan> deletedPlans = new();

			foreach (PXResult<INItemPlan, INPlanType> res in poDemands)
			{
				INItemPlan plan = PXCache<INItemPlan>.CreateCopy(res);
				INPlanType planType = res;

				//avoid ReadItem()
				if (PlanCache.GetStatus(plan) != PXEntryStatus.Inserted)
					PlanCache.SetStatus(plan, PXEntryStatus.Notchanged);

				//Original Schedule Marked for PO / Allocated on Remote Whse
				//SOLineSplit schedule = PXSelect<SOLineSplit, Where<SOLineSplit.planID, Equal<Required<SOLineSplit.planID>>, And<SOLineSplit.completed, Equal<False>>>>.Select(this, plan.DemandPlanID);
				SOLineSplit schedule =
					PXSelect<SOLineSplit,
					Where<SOLineSplit.planID, Equal<Required<SOLineSplit.planID>>>>
					.Select(Base, plan.DemandPlanID);

				decimal? baseQtyLeftToReceive = 0m, baseQtyReceived = 0m;
				if (schedule != null)
				{
					baseQtyLeftToReceive = schedule.BaseQty - schedule.BaseReceivedQty;
					baseQtyReceived = (plan.PlanQty < baseQtyLeftToReceive) ? plan.PlanQty : baseQtyLeftToReceive;
				}

				if (baseQtyReceived > 0m && (schedule.Completed == false || SOSplitCache.GetStatus(schedule) == PXEntryStatus.Updated))
				{
					schedule = PXCache<SOLineSplit>.CreateCopy(schedule);

					if (plan.PlanQty < baseQtyLeftToReceive)
					{
						schedule.BaseReceivedQty += plan.PlanQty;
						schedule.ReceivedQty = INUnitAttribute.ConvertFromBase(SOSplitCache, schedule.InventoryID, schedule.UOM, (decimal)schedule.BaseReceivedQty, INPrecision.QUANTITY);
					}
					else
					{
						schedule.BaseReceivedQty = schedule.BaseQty;
						schedule.ReceivedQty = schedule.Qty;
					}

					SOSplitCache.Update(schedule);

					INItemPlan origplan =
						PXSelect<INItemPlan,
						Where<INItemPlan.planID, Equal<Required<INItemPlan.planID>>>>
						.Select(Base, plan.DemandPlanID);
					if (origplan != null)
					{
						origplan.PlanQty = schedule.BaseQty - schedule.BaseReceivedQty;
						PlanCache.Update(origplan);
					}

					//select Allocated line if any, exclude allocated on Remote Whse
					PXSelectBase<INItemPlan> cmd = new
						PXSelectJoin<INItemPlan,
						InnerJoin<SOLineSplit, On<SOLineSplit.planID, Equal<INItemPlan.planID>>>,
						Where<
							INItemPlan.demandPlanID, Equal<Required<INItemPlan.demandPlanID>>,
							And<SOLineSplit.isAllocated, Equal<True>,
							And<SOLineSplit.siteID, Equal<Required<SOLineSplit.siteID>>>>>>(Base);
					if (!string.IsNullOrEmpty(plan.LotSerialNbr))
						cmd.WhereAnd<Where<INItemPlan.lotSerialNbr, Equal<Required<INItemPlan.lotSerialNbr>>>>();

					PXResult<INItemPlan> allocRes = cmd.Select(plan.DemandPlanID, plan.SiteID, plan.LotSerialNbr);
					if (allocRes != null)
					{
						schedule = PXResult.Unwrap<SOLineSplit>(allocRes);
						SOSplitCache.SetStatus(schedule, PXEntryStatus.Notchanged);

						schedule = PXCache<SOLineSplit>.CreateCopy(schedule);
						schedule.BaseQty += baseQtyReceived;
						schedule.Qty = INUnitAttribute.ConvertFromBase(SOSplitCache, schedule.InventoryID, schedule.UOM, (decimal)schedule.BaseQty, INPrecision.QUANTITY);
						schedule.POReceiptType = poReceiptKey.Type;
						schedule.POReceiptNbr = poReceiptKey.Nbr;
						SOSplitCache.Update(schedule);

						INItemPlan allocPlan = PXCache<INItemPlan>.CreateCopy(res);
						allocPlan.PlanQty += baseQtyReceived;
						PlanCache.Update(allocPlan);

						planType = PXCache<INPlanType>.CreateCopy(planType);
						planType.ReplanOnEvent = null;
						planType.DeleteOnEvent = true;
					}
					else
					{
						SOOrderCache.Rows.Current = PXParentAttribute.SelectParent<SOOrder>(SOSplitCache, schedule);
						long? oldPlanID = schedule.PlanID;
						SOLineSplit existingSplit = correctionReceipt != null ? GetExistingSOSplitWithShipment(correctionReceipt, schedule, plan) : null;

						if (existingSplit == null)
						{
							schedule = PXCache<SOLineSplit>.CreateCopy(schedule);
							ClearScheduleReferences(ref schedule);
						}
						else
						{
							schedule = existingSplit;
							schedule.Completed = false;
							schedule.PlanID = null;
						}

						schedule.IsAllocated = schedule.IsStockItem == false || (planType.ReplanOnEvent != INPlanConstants.Plan60);
						schedule.LotSerialNbr = plan.LotSerialNbr;
						schedule.POCreate = false;
						schedule.POSource = null;
						schedule.POReceiptType = poReceiptKey.Type;
						schedule.POReceiptNbr = poReceiptKey.Nbr;
						schedule.SiteID = plan.SiteID;
						schedule.CostCenterID = plan.CostCenterID;
						schedule.VendorID = null;

						schedule.BaseReceivedQty = 0m;
						schedule.ReceivedQty = 0m;
						schedule.QtyOnOrders = 0m;
						schedule.BaseQty = baseQtyReceived;
						schedule.Qty = INUnitAttribute.ConvertFromBase(SOSplitCache, schedule.InventoryID, schedule.UOM, (decimal)schedule.BaseQty, INPrecision.QUANTITY);

						if (!string.IsNullOrEmpty(schedule.LotSerialNbr) && schedule.CostCenterID != CostCenter.FreeStock)
						{
							SOLine line = PXParentAttribute.SelectParent<SOLine>(SOSplitCache, schedule);
							if (line?.IsSpecialOrder == true)
							{
								var inventoryItem = InventoryItem.PK.Find(Base, schedule.InventoryID);
								var lotSerClass = INLotSerClass.PK.Find(Base, inventoryItem?.LotSerClassID);
								if (lotSerClass?.LotSerTrack == INLotSerTrack.SerialNumbered)
								{
									schedule.UOM = inventoryItem.BaseUnit;
									schedule.Qty = baseQtyReceived;
								}
							}
						}

						//update SupplyPlanID in existing item plans (replenishment)
						foreach (PXResult<INItemPlan> demandRes in
							PXSelect<INItemPlan,
							Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>
							.Select(Base, oldPlanID))
						{
							INItemPlan demandPlan = PXCache<INItemPlan>.CreateCopy(demandRes);
							PlanCache.SetStatus(demandPlan, PXEntryStatus.Notchanged);
							demandPlan.SupplyPlanID = plan.PlanID;
							PlanCache.Update(demandPlan);
						}

						schedule.PlanID = plan.PlanID;

						if (existingSplit == null)
						{
							schedule = SOSplitCache.Insert(schedule);
						}
						else
						{
							foreach (INItemPlan shipmentPlan in
								SelectFrom<INItemPlan>.
								InnerJoin<SOShipLineSplit>.On<SOShipLineSplit.FK.ItemPlan>.
								Where<SOShipLineSplit.FK.OriginalOrderLineSplit.SameAsCurrent>.
								View.SelectMultiBound(Base, new[] { schedule }))
							{
								shipmentPlan.OrigPlanID = plan.PlanID;
								PlanCache.Update(shipmentPlan);
							}

							schedule = SOSplitCache.Update(schedule);
						}

						insertedSchedules.Add(schedule);

						plan.PlanQty = baseQtyReceived;
						plan.UOM = schedule.UOM;
						PlanCache.Update(plan);
					}
				}
				else if (plan.DemandPlanID != null)
				{
					//Original schedule was completed/plan record deleted by Cancel Order or Confirm Shipment
					planType = PXCache<INPlanType>.CreateCopy(planType);
					planType.ReplanOnEvent = null;
					planType.DeleteOnEvent = true;
				}
				else
				{
					//Original schedule Marked for PO
					//TODO: verify this is sufficient for Original SO marked for TR.
					schedule =
						PXSelect<SOLineSplit,
						Where<
							SOLineSplit.planID, Equal<Required<SOLineSplit.planID>>,
							And<SOLineSplit.completed, Equal<False>>>>
						.Select(Base, plan.PlanID);
					if (schedule != null)
					{
						SOSplitCache.SetStatus(schedule, PXEntryStatus.Notchanged);
						schedule = PXCache<SOLineSplit>.CreateCopy(schedule);

						schedule.Completed = (schedule.OpenChildLineCntr == 0);
						schedule.POCompleted = true;
						splitsToDeletePlanID.Add(schedule);
						SOSplitCache.Update(schedule);

						INItemPlan origplan =
							PXSelect<INItemPlan,
							Where<INItemPlan.planID, Equal<Required<INItemPlan.planID>>>>
							.Select(Base, plan.PlanID);
						deletedPlans.Add(origplan);

						PlanCache.Delete(origplan);
					}
				}

				if (planType.ReplanOnEvent != null)
				{
					plan.PlanType = planType.ReplanOnEvent;
					plan.SupplyPlanID = null;
					plan.DemandPlanID = null;
					PlanCache.Update(plan);
				}
				else if (planType.DeleteOnEvent == true)
				{
					PlanCache.Delete(plan);
				}
			}

			//Create new schedules for partially received schedules marked for PO.
			SOLineSplit prevSplit = null;
			foreach (SOLineSplit newsplit in insertedSchedules)
			{
				if (prevSplit != null
					&& prevSplit.OrderType == newsplit.OrderType
					&& prevSplit.OrderNbr == newsplit.OrderNbr
					&& prevSplit.LineNbr == newsplit.LineNbr
					&& prevSplit.InventoryID == newsplit.InventoryID
					&& prevSplit.SubItemID == newsplit.SubItemID
					&& prevSplit.ParentSplitLineNbr == newsplit.ParentSplitLineNbr
					&& prevSplit.LotSerialNbr != null && newsplit.LotSerialNbr != null)
					continue;

				SOLineSplit parentSchedule =
					PXSelect<SOLineSplit,
					Where<
						SOLineSplit.orderType, Equal<Required<SOLineSplit.orderType>>,
						And<SOLineSplit.orderNbr, Equal<Required<SOLineSplit.orderNbr>>,
						And<SOLineSplit.lineNbr, Equal<Required<SOLineSplit.lineNbr>>,
						And<SOLineSplit.splitLineNbr, Equal<Required<SOLineSplit.parentSplitLineNbr>>>>>>>
					.Select(Base, newsplit.OrderType, newsplit.OrderNbr, newsplit.LineNbr, newsplit.ParentSplitLineNbr);

				if (parentSchedule?.POCompleted == true
					&& (parentSchedule.Completed == true || parentSchedule.OpenChildLineCntr != 0)
					&& parentSchedule.BaseQty > parentSchedule.BaseQtyOnOrders + parentSchedule.BaseReceivedQty
					&& deletedPlans.Exists(x => x.PlanID == parentSchedule.PlanID))
				{
					SOOrderCache.Rows.Current = PXParentAttribute.SelectParent<SOOrder>(SOSplitCache, parentSchedule);

					parentSchedule = PXCache<SOLineSplit>.CreateCopy(parentSchedule);
					INItemPlan demand = PXCache<INItemPlan>.CreateCopy(deletedPlans.First(x => x.PlanID == parentSchedule.PlanID));

					UpdateSchedulesFromCompletedPO(parentSchedule, demand);
				}

				prevSplit = newsplit;
			}

			//Added because of MySql AutoIncrement counters behavior
			foreach (SOLineSplit split in splitsToDeletePlanID)
			{
				if (SOSplitCache.Locate(split) is { } schedule)
				{
					schedule.PlanID = null;
					SOSplitCache.Update(schedule);
				}
			}

			foreach (SOLineSplit newSplit in insertedSchedules)
			{
				BreakupSplitByUom(newSplit);
			}
		}

		protected virtual SOLineSplit GetExistingSOSplitWithShipment(POReceipt receipt, SOLineSplit parentSchedule, INItemPlan plan)
		{
			if (receipt == null)
				return null;

			return
				SelectFrom<SOLineSplit>.
				Where<
					SOLineSplit.orderNbr.IsEqual<SOLineSplit.orderNbr.FromCurrent>.
					And<SOLineSplit.orderType.IsEqual<SOLineSplit.orderType.FromCurrent>>.
					And<SOLineSplit.lineNbr.IsEqual<SOLineSplit.lineNbr.FromCurrent>>.
					And<SOLineSplit.siteID.IsEqual<INItemPlan.siteID.FromCurrent>>.
					And<SOLineSplit.inventoryID.IsEqual<SOLineSplit.inventoryID.FromCurrent>>.
					And<SOLineSplit.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>>.
					And<SOLineSplit.pOReceiptNbr.IsEqual<POReceipt.origReceiptNbr.FromCurrent>>.
					And<SOLineSplit.parentSplitLineNbr.IsEqual<SOLineSplit.splitLineNbr.FromCurrent>>.
					And<SOLineSplit.baseShippedQty.IsGreater<decimal0>>.
					And<SOLineSplit.baseQty.IsEqual<decimal0>>.
					And<SOLineSplit.completed.IsEqual<True>>.
					And<Brackets<INItemPlan.lotSerialNbr.FromCurrent.NoDefault.IsNull.
							Or<INItemPlan.lotSerialNbr.FromCurrent.NoDefault.IsEqual<EmptyString>>>.
						And<SOLineSplit.lotSerialNbr.IsNull.
							Or<SOLineSplit.lotSerialNbr.IsEqual<EmptyString>>>.
						Or<SOLineSplit.lotSerialNbr.IsEqual<INItemPlan.lotSerialNbr.FromCurrent.NoDefault>>>.
					And<SOLineSplit.baseShippedQty.IsLessEqual<INItemPlan.planQty.FromCurrent>>>.
				OrderBy<SOLineSplit.baseShippedQty.Desc>.
				View.SelectSingleBound(Base, new object[] { receipt, parentSchedule, plan });
		}
	}
}
