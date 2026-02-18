using PX.Data;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class POLinePlanOpen : POLinePlanOpen<POReceiptEntry>
	{
	}

	public abstract class POLinePlanOpen<TGraph> : POLinePlanBase<TGraph, POLine>
		where TGraph : PXGraph
	{
		public override void _(Events.RowUpdated<POOrder> e)
		{
			base._(e);

			if (e.Row != null && e.OldRow != null && !e.Cache.ObjectsEqual<POOrder.hold>(e.Row, e.OldRow))
			{
				foreach (POLine split in PXSelect<POLine,
					Where<POLine.orderType, Equal<Current<POOrder.orderType>>,
						And<POLine.orderNbr, Equal<Current<POOrder.orderNbr>>>>>
					.SelectMultiBound(Base, new[] { e.Row }))
				{
					Base.Caches<POLine>().RaiseRowUpdated(split, PXCache<POLine>.CreateCopy(split));
				}
			}
		}
	}
}
