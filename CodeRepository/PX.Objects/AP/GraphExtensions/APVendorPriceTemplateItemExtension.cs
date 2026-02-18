using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AP
{
	public class APVendorPriceMaintTemplateItemExtension : PXGraphExtension<APVendorPriceMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.matrixItem>();

		public delegate BqlCommand CreateUnitCostSelectCommandParameterLessOrig();
		/// Overrides <seealso cref="APVendorPriceMaint.CreateUnitCostSelectCommand()" />
		[PXOverride]
		public BqlCommand CreateUnitCostSelectCommand(
			CreateUnitCostSelectCommandParameterLessOrig base_CreateUnitCostSelectCommand) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			return base_CreateUnitCostSelectCommand().OrderByNew(typeof(OrderBy<Desc<APVendorPrice.isPromotionalPrice,
						Desc<APVendorPrice.siteID,
						Desc<APVendorPrice.vendorID,
						Asc<InventoryItem.isTemplate,
						Desc<APVendorPrice.breakQty>>>>>>));
		}

		public delegate int?[] GetInventoryIDsOrig(PXCache sender, int? inventoryID);
		/// Overrides <seealso cref="APVendorPriceMaint.GetInventoryIDs(PXCache, int?)" />
		[PXOverride]
		public int?[] GetInventoryIDs(PXCache sender, int? inventoryID,
			GetInventoryIDsOrig base_GetInventoryIDs) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			int? templateInventoryID = InventoryItem.PK.Find(sender.Graph, inventoryID)?.TemplateItemID;

			return templateInventoryID != null ? new int?[] { inventoryID, templateInventoryID } : base_GetInventoryIDs(sender, inventoryID);
		}
	}
}
