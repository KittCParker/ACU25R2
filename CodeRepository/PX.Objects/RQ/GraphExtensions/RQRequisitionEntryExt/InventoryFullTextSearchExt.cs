using PX.Data;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.RQ.GraphExtensions.RQRequisitionEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<RQRequisitionEntry, RQRequisitionLine, RQRequisitionLine.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
