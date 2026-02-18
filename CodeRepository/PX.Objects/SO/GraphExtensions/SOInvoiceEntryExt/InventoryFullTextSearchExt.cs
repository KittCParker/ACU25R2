using PX.Data;
using PX.Objects.AR;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<SOInvoiceEntry, ARTran, ARTran.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
