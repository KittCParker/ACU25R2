using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintExt
{
	public class PossibleRelatedItemsProcessExt : RelatedItems.GraphExtensions.PossibleRelatedItemsProcessExt<InventoryItemMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItemAssistant>();
	}
}
