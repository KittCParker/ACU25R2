using PX.Data;
using System.Collections.Generic;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Due to PX.Data.Parent not triggering a formula to update, add this to AMEstimateOper fields where the change of value should re-trigger estimate overhead row formulas
	/// </summary>
	public class TriggerEstimateOvhdFormulaAttribute : PXEventSubscriberAttribute, IPXFieldUpdatedSubscriber
	{
		public void FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var amEstimateOper = (AMEstimateOper)e.Row;
			if (amEstimateOper == null)
			{
				return;
			}

			var list = new List<AMEstimateOvhd>();
			var estimateOvhdCache = cache.Graph.Caches<AMEstimateOvhd>();

			foreach (AMEstimateOvhd estimateOvhd in PXSelect<AMEstimateOvhd, Where<AMEstimateOvhd.estimateID,
				Equal<Required<AMEstimateOper.estimateID>>, And<AMEstimateOvhd.revisionID, Equal<Required<AMEstimateOper.revisionID>>,
					And<AMEstimateOvhd.operationID, Equal<Required<AMEstimateOper.operationID>>
					>>>>.Select(cache.Graph, amEstimateOper.EstimateID, amEstimateOper.RevisionID, amEstimateOper.OperationID))
			{
				estimateOvhdCache.RaiseFieldUpdated<AMEstimateOvhd.overheadCostRate>(estimateOvhd, estimateOvhd.OverheadCostRate);
				var newRow = PXCache<AMEstimateOvhd>.CreateCopy(estimateOvhd);
				list.Add(newRow);
			}

			bool IsReadOnly = cache.GetStatus(e.Row) == PXEntryStatus.Notchanged;

			PXFormulaAttribute.CalcAggregate<AMEstimateOvhd.variableOvhdOperCost>(estimateOvhdCache, e.Row, IsReadOnly);
			cache.RaiseFieldUpdated<AMEstimateOper.variableOverheadCalcCost>(e.Row, null);

			foreach (AMEstimateOvhd estimateOvhd in list)
			{
				estimateOvhdCache.Update(estimateOvhd);
			}
		}
	}
}
