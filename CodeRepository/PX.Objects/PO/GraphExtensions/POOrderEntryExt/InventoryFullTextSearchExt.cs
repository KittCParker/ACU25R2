using PX.Data;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<POOrderEntry, POLine, POLine.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
