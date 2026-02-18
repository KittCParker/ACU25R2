using PX.Data;

using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;

namespace PX.Objects.SO.GraphExtensions.SO2PO
{
	/// <summary>
	/// A generic extension that extends the abstract <see cref="SO2POSyncBase{TGraph}"/> graph extension.
	/// It handles synchronization between purchase orders and sales orders.
	/// </summary>
	public class SO2POSyncFromPOOrderExtension<TGraph> : SO2POSyncBase<TGraph>
		where TGraph : PXGraph
	{
		public virtual void Process((string Type, string Nbr) poOrderKey)
		{
			if (poOrderKey.Nbr == null)
				return;

			//Search for completed/cancelled POLines with uncompleted linked schedules
			foreach (PXResult<POLine, POOrder, SOLineSplit> res in
				PXSelectJoin<POLine,
				InnerJoin<POOrder, On<POLine.FK.Order>,
				InnerJoin<SOLineSplit, On<
					SOLineSplit.pOType, Equal<POLine.orderType>,
					And<SOLineSplit.pONbr, Equal<POLine.orderNbr>,
					And<SOLineSplit.pOLineNbr, Equal<POLine.lineNbr>>>>>>,
				Where<
					POLine.orderType, Equal<Required<POLine.orderType>>,
					And<POLine.orderNbr, Equal<Required<POLine.orderNbr>>,
					And2<Where<
						POLine.cancelled, Equal<boolTrue>,
						Or<POLine.completed, Equal<boolTrue>>>,
					And<POOrder.orderType, Equal<POOrderType.dropShip>,
					And<POOrder.isLegacyDropShip, Equal<True>,
					And<SOLineSplit.receivedQty, LessEqual<SOLineSplit.qty>,
					And<SOLineSplit.pOCancelled, NotEqual<boolTrue>,
					And<SOLineSplit.completed, NotEqual<boolTrue>>>>>>>>>>
				.Select(Base, poOrderKey.Type, poOrderKey.Nbr))
			{
				POLine poline = res;
				SOLineSplit parentSchedule = PXCache<SOLineSplit>.CreateCopy(res);
				INItemPlan selectedPlan = INItemPlan.PK.Find(Base, parentSchedule.PlanID);
				if (selectedPlan != null && selectedPlan.SupplyPlanID == poline.PlanID)
				{
					INItemPlan plan = PXCache<INItemPlan>.CreateCopy(selectedPlan);

					SOOrderCache.Rows.Current = PXParentAttribute.SelectParent<SOOrder>(SOSplitCache, parentSchedule);

					if (parentSchedule.Completed != true && parentSchedule.POCancelled != true && parentSchedule.BaseQty >= parentSchedule.BaseReceivedQty)
					{
						bool cancelDropShip = poline.Cancelled == true && POLineType.IsDropShip(poline.LineType);

						UpdateSchedulesFromCompletedPO(parentSchedule, plan, cancelDropShip);

						if (PlanCache.GetStatus(plan) != PXEntryStatus.Inserted)
							PlanCache.Delete(plan);

						SOSplitCache.SetStatus(parentSchedule, PXEntryStatus.Notchanged);
						parentSchedule = PXCache<SOLineSplit>.CreateCopy(parentSchedule);

						parentSchedule.PlanID = null;
						parentSchedule.Completed = true;

						parentSchedule.POCompleted = poline.Completed;
						parentSchedule.POCancelled = poline.Cancelled;
						SOSplitCache.Update(parentSchedule);
					}
				}
			}
		}
	}
}
