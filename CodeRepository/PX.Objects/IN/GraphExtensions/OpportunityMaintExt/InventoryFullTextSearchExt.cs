using PX.Data;
using PX.Objects.CR;

namespace PX.Objects.IN.GraphExtensions.OpportunityMaintExt
{
	public class InventoryFullTextSearchExt : InventoryFullTextSearchExtBase<OpportunityMaint, CROpportunityProducts, CROpportunityProducts.inventoryID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();
	}
}
