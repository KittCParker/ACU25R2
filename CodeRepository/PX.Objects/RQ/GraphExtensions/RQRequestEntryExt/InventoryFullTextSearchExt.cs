using PX.Data;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.RQ.GraphExtensions.RQRequestEntryExt
{
	public class InventoryFullTextSearchExt: InventoryFullTextSearchExtBase<RQRequestEntry, RQRequestLine, RQRequestLine.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
