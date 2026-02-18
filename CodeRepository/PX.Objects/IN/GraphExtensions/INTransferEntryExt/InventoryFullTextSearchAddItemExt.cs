using PX.Data;
using System;
using System.Linq;
using INTransferStatusSelected = PX.Objects.IN.INTransferEntry.SiteStatusLookup.INSiteStatusSelected;

namespace PX.Objects.IN.GraphExtensions.INTransferEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<INTransferEntry,
		InventoryFullTextSearchExt, INTran, INTran.inventoryID,
		INTransferEntry.SiteStatusLookup, INRegister, INTransferStatusSelected, INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		protected override bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 4 &&
				nameof(INTransferStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(INTransferStatusSelected.SiteID).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(INTransferStatusSelected.LocationID).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				nameof(INTransferStatusSelected.SubItemID).Equals(sortcolumns[3], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}
	}
}
