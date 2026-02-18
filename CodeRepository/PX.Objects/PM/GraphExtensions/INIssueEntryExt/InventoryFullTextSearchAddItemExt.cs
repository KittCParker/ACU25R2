using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.PM.GraphExtensions.INIssueEntryExt
{
	//todo: seems like PM.SiteStatusLookup competes with INIssueEntry.SiteStatusLookup because it is always active. We should do something about it
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<INIssueEntry,
		PX.Objects.IN.GraphExtensions.INIssueEntryExt.InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		PX.Objects.PM.SiteStatusLookup, INRegister, INSiteStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}

	public class InventoryFullTextSearchAddItemPMExt : InventoryFullTextSearchAddItemExtBase<INIssueEntry,
		PX.Objects.IN.GraphExtensions.INIssueEntryExt.InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		PX.Objects.PM.SiteStatusLookupProjInventoryExt, INRegister, INSiteStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>() && PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
