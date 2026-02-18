using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INReceiptEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<INReceiptEntry,
		InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		INReceiptEntry.SiteStatusLookup, INRegister, INSiteStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
