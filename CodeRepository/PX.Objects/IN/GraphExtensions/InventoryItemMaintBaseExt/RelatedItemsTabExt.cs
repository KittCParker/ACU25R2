using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.RelatedItems;
using System;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintBaseExt
{
	public class RelatedItemsTabExt: RelatedItemsTab<InventoryItemMaintBase>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItems>() || PXAccess.FeatureInstalled<FeaturesSet.commerceIntegration>();

		/// Overrides <seealso cref="InventoryItemMaintBase.Persist"/>
		[PXOverride]
		public void Persist( // TODO: override PrePersist instead
			Action base_Persist)
        {
			CheckForDuplicates();

			base_Persist();
        }
	}
}
