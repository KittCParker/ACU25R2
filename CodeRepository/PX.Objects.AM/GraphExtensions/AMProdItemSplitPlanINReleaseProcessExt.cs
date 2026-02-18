#nullable enable
using PX.Objects.IN.InventoryRelease;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions
{
	public class AMProdItemSplitPlanINReleaseProcessExt : AMProdItemSplitPlan<INReleaseProcess>
	{
		public static bool IsActive() => INReleaseProcessAMExtension.IsActive();

		protected override INItemPlan FetchPlan(AMProdItemSplit origRow)
		{
			if (origRow != null && origRow.PlanID.GetValueOrDefault() > 0)
			{
				return FetchCachedPlan(origRow) ?? base.FetchPlan(origRow);
			}

			return base.FetchPlan(origRow);
		}

		protected override AMProdItem GetParentProdItem(AMProdItemSplit split)
			=> (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = split?.OrderType, ProdOrdID = split?.ProdOrdID })
				?? base.GetParentProdItem(split);

		protected override bool IsProdItemStateCompleted(AMProdItem parent) => false;
	}
}
