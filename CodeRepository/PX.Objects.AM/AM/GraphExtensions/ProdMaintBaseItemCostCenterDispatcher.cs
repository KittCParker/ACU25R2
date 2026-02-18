using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Material Cost Center dispatcher for <see cref="AMProdItem"/>
	/// </summary>
	/// <typeparam name="TGraph"></typeparam>
	public abstract class ProdMaintBaseItemCostCenterDispatcher<TGraph> : CostCenterDispatcher<TGraph, AMProdItem, AMProdItem.costCenterID>
		where TGraph : ProdMaintBase<TGraph>, new()
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMProdItem.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMProdItemSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<AMProdItem, AMProdItem.costCenterID> e)
		{
			var row = e.Row;
			if (row.UpdateProject == false || row.ProjectID == null || row.TaskID == null || row.SiteID == null)
			{
				e.NewValue = CostCenter.FreeStock;
				e.Cancel = true;
				return;
			}
			int newCostCenterID = GetCostCenterIDByLine(row);
			var oldCostCenterID = (int?)e.Cache.GetValue<AMProdItem.costCenterID>(row);
			e.NewValue = newCostCenterID;
			if (oldCostCenterID != newCostCenterID)
			{
				e.NewValue = newCostCenterID;
				foreach (AMProdItemSplit split in SelectFrom<AMProdItemSplit>
					.Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>.And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, row.OrderType, row.ProdOrdID))
				{
					e.Cache.Graph.Caches<AMProdItemSplit>().RaiseFieldDefaulting<AMProdItemSplit.costCenterID>(split, out var _);
				}
			}
			e.Cancel = true;
		}

		protected virtual void _(
			Events.FieldDefaulting<AMProdItemSplit, AMProdItemSplit.costCenterID> e)
		{
			AMProdItem row = PXParentAttribute.SelectParent<AMProdItem>(Base.Caches<AMProdItemSplit>(), e.Row);
			e.NewValue = GetCostCenterIDByLine(row);
			e.Cancel = true;
		}
	}
}
