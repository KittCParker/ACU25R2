using PX.Data;
using PX.Objects.PO;
using PX.Objects.Extensions.AddItemLookup;
using PX.Data.BQL.Fluent;

namespace PX.Objects.RQ.GraphExtensions
{
	public abstract class RQSiteStatusLookupBaseExt<TGraph, TDocument, TLine> : SiteStatusLookupExt<TGraph, TDocument, TLine, RQSiteStatusSelected, POSiteStatusFilter>
		where TGraph : PXGraph
		where TDocument : class, IBqlTable, new()
		where TLine : class, IBqlTable, new()
	{
		protected override PXView CreateItemInfoView()
		{
			RQRequestClass curClass = (RQRequestClass) Base.Caches<RQRequestClass>().Current;
			if (curClass != null && curClass.RestrictItemList == true)
			{
				return CreateRestrictedIntView();
			}
			return base.CreateItemInfoView();
		}

		private PXView CreateRestrictedIntView()
		{
			BqlCommand command = new
				SelectFrom<RQSiteStatusSelected>.
				InnerJoin<RQRequestClassItem>.
					On<RQRequestClassItem.inventoryID.IsEqual<RQSiteStatusSelected.inventoryID>.
					And<RQRequestClassItem.reqClassID.IsEqual<RQRequestClass.reqClassID.FromCurrent>>>().
				WhereAnd(CreateWhere());

			return new LookupView(Base, command);
		}
	}
}
