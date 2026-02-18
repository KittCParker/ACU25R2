using PX.Data;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<SOOrderEntry, SOLine, SOLine.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
