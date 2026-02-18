using PX.Data;

namespace PX.Objects.IN.GraphExtensions.INIssueEntryExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<INIssueEntry, INTran, INTran.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
