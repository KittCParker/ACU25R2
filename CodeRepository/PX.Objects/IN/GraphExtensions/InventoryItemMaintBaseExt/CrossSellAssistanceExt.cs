using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.RelatedItems.GraphExtensions;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintBaseExt
{
	public class CrossSellAssistanceExt : CrossSellAssistance<InventoryItemMaintBase>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItemAssistant>();
	}
}
