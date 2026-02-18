using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INTransferEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<INTransferEntry, INTran, INTran.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
