using PX.Data;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.IN;
using PX.Objects.IN.Matrix.Graphs;
using System.Collections.Generic;

namespace PX.Objects.AM.GraphExtensions
{
	public class InventoryItemMaintBaseAMExtension : PXGraphExtension<InventoryItemMaintBase>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		public delegate InventoryItem CopyTemplateItemDelegate(InventoryItem item, InventoryItem templateItem, List<string> excludeFields);

		/// Overrides <seealso cref="PXGraph.CopyPasteGetScript(bool, List{Api.Models.Command}, List{Api.Models.Container})"/>
		[PXOverride]
		public InventoryItem CopyTemplateItem(InventoryItem item, InventoryItem templateItem, List<string> excludeFields,
			CopyTemplateItemDelegate base_CopyTemplateItem) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (excludeFields == null)
			{
				excludeFields = new List<string>();
			}

			excludeFields.AddRange(new[]
			{
				nameof(InventoryItemExt.aMSourceSiteID),
				nameof(InventoryItemExt.aMSafetyStock),
				nameof(InventoryItemExt.aMMinQty),
				nameof(InventoryItemExt.aMMinOrdQty),
				nameof(InventoryItemExt.aMMaxOrdQty),
				nameof(InventoryItemExt.aMLotSize),
				nameof(InventoryItem.replenishmentSource),
				nameof(InventoryItemExt.aMMFGLeadTime)
			});

			return base_CopyTemplateItem(item, templateItem, excludeFields);
		}
	}
}
