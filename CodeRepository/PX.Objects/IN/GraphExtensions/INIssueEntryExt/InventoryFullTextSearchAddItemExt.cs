using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INIssueEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<INIssueEntry,
		InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		INIssueEntry.SiteStatusLookup, INRegister, INSiteStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
