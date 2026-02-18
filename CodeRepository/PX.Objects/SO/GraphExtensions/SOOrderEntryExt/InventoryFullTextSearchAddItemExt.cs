using PX.Data;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.GraphExtensions;
using System;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	[PXProtectedAccess]
	public abstract class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<SOOrderEntry,
		InventoryFullTextSearchExt, SOLine, SOLine.inventoryID,
		SOOrderSiteStatusLookupExt, SOOrder, SOOrderSiteStatusSelected, SOSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		protected override bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 3 &&
				nameof(SOOrderSiteStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(SOOrderSiteStatusSelected.SiteCD).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(SOOrderSiteStatusSelected.SubItemCD).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}
	}
}
