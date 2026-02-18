using PX.Data;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.PO;
using System;
using System.Linq;

namespace PX.Objects.RQ.GraphExtensions.RQRequestEntryExt
{
	public class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<RQRequestEntry,
		InventoryFullTextSearchExt, RQRequestLine, RQRequestLine.inventoryID,
		RQRequestSiteStatusLookupExt, RQRequest, RQSiteStatusSelected, POSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		protected override bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 3 &&
				nameof(RQSiteStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(RQSiteStatusSelected.SiteCD).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(RQSiteStatusSelected.SubItemCD).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}
	}
}
