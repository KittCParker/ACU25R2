using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INReceiptEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<INReceiptEntry, INTran, INTran.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
