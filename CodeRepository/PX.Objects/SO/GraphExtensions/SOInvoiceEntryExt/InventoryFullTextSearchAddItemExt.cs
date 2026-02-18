using PX.Data;
using PX.Objects.AR;
using PX.Objects.IN.GraphExtensions;
using System;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	[PXProtectedAccess]
	public abstract class InventoryFullTextSearchAddItemExt : InventoryFullTextSearchAddItemExtBase<SOInvoiceEntry,
		InventoryFullTextSearchExt, ARTran, ARTran.inventoryID,
		SOInvoiceSiteStatusLookupExt, ARInvoice, SOInvoiceSiteStatusSelected, SOSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		protected override bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 3 &&
				nameof(SOInvoiceSiteStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(SOInvoiceSiteStatusSelected.SiteCD).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(SOInvoiceSiteStatusSelected.SubItemCD).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}
	}
}
