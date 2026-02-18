using PX.Data;
using PX.Objects.IN.GraphExtensions;
using System;
using System.Linq;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<POOrderEntry,
		InventoryFullTextSearchExt, POLine, POLine.inventoryID,
		POOrderSiteStatusLookupExt, POOrder, POSiteStatusSelected, POSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		protected override bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 3 &&
				nameof(POSiteStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(POSiteStatusSelected.SiteCD).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(POSiteStatusSelected.SubItemCD).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}
	}
}
