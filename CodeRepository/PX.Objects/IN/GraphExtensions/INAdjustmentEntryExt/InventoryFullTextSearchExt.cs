using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INAdjustmentEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<INAdjustmentEntry, INTran, INTran.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
