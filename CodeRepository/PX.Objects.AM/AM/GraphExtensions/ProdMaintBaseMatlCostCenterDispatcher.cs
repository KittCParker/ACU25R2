using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Material Cost Center dispatcher for <see cref="AMProdMatl"/>
	/// </summary>
	/// <typeparam name="TGraph"></typeparam>
	public abstract class ProdMaintBaseMatlCostCenterDispatcher<TGraph> : CostCenterDispatcher<TGraph, AMProdMatl, AMProdMatl.costCenterID>
		where TGraph : ProdMaintBase<TGraph>, new()
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMProdMatlSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<AMProdMatl, AMProdMatl.costCenterID> e)
		{
			var row = (AMProdMatl)e.Row;
			AMProdItem parent = PXParentAttribute.SelectParent<AMProdItem>(e.Cache, row);
			if (parent.ProjectID == null || parent.TaskID == null || parent.SiteID == null)
			{
				e.NewValue = CostCenter.FreeStock;
				e.Cancel = true;
				return;
			}
			int newCostCenterID = GetCostCenterIDByLine(row);
			var oldCostCenterID = (int?)e.Cache.GetValue<AMProdMatl.costCenterID>(row);
			if (oldCostCenterID != newCostCenterID)
			{
				e.NewValue = newCostCenterID;
				e.Cancel = e.NewValue != null;

				foreach (AMProdMatlSplit split in PXParentAttribute.SelectChildren(e.Cache, row, typeof(AMProdMatl)))
				{
					e.Cache.Graph.Caches<AMProdMatlSplit>().RaiseFieldDefaulting<AMProdMatlSplit.costCenterID>(split, out var _);
				}
			}
		}

		protected virtual void _(
			Events.FieldDefaulting<AMProdMatlSplit, AMProdMatlSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<AMProdMatl>(e.Cache, e.Row)?.CostCenterID ?? CostCenter.FreeStock;
			e.Cancel = true;
		}
	}
}
