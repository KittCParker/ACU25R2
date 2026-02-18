using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INAdjustmentEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<INAdjustmentEntry,
		InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		INAdjustmentEntry.SiteStatusLookup, INRegister, INSiteStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
