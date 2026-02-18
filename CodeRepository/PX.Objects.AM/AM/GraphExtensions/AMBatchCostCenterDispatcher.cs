using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM
{
	/// <summary>
	/// Cost center dispatcher for <see cref="AMMTran"/>
	/// </summary>
	public class AMBatchCostCenterDispatcher : CostCenterDispatcher<AMBatchEntryBase, AMMTran, AMMTran.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMMTran.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<AMMTran, AMMTran.costCenterID> e)
		{
			var row = (AMMTran)e.Row;
			if (row == null) e.NewValue = CostCenter.FreeStock;
			else
			{
				if (row.ProjectID == null || row.TaskID == null || row.SiteID == null)
				{
					e.NewValue = CostCenter.FreeStock;
					e.Cancel = true;
					return;
				}
				int newCostCenterID = GetCostCenterIDByLine(row);
				var oldCostCenterID = (int?)e.Cache.GetValue<AMMTran.costCenterID>(row);
				if (oldCostCenterID != newCostCenterID)
				{
					e.NewValue = newCostCenterID;
				}
			}
		}

		protected virtual void _(
			Events.FieldDefaulting<AMMTranSplit, AMMTranSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<AMMTran>(e.Cache, e.Row)?.CostCenterID;
			e.Cancel = true;
		}

	}
}
