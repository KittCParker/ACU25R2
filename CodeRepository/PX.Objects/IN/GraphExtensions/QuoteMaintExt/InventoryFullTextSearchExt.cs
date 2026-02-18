using PX.Data;
using PX.Objects.CR;

namespace PX.Objects.IN.GraphExtensions.QuoteMaintExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<QuoteMaint, CROpportunityProducts, CROpportunityProducts.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
