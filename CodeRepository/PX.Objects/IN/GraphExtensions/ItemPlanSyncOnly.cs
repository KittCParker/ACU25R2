using PX.Data;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class ItemPlanSyncOnly<TGraph, TItemPlanSource> : ItemPlanBase<TGraph, TItemPlanSource>
		where TGraph : PXGraph
		where TItemPlanSource : class, IItemPlanSource, IBqlTable, new()
	{
		public override void Initialize()
		{
			base.Initialize();

			if (!Base.Views.Caches.Contains(typeof(TItemPlanSource)))
				Base.Views.Caches.Add(typeof(TItemPlanSource));
		}
	}
}
