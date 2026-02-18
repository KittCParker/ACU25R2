using PX.Data;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<POReceiptEntry, POReceiptLine, POReceiptLine.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
