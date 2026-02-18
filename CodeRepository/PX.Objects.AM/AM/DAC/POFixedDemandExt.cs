using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;

namespace PX.Objects.AM
{
	/// <summary>
	/// Attach more details which are missing in POFixedDemand DAC which are used for Manufacturing module
	/// </summary>
	public sealed class POFixedDemandExt : PXCacheExtension<POFixedDemand>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

		#region InventoryCD
		/// <inheritdoc cref="InventoryItem.InventoryCD"/>
		[PXDBString(BqlField = typeof(InventoryItem.inventoryCD))]
		[PXUIField(DisplayName = "Inventory ID")]
		public string InventoryCD { get; set; }
		/// <inheritdoc cref="InventoryCD"/>
		public abstract class inventoryCD : PX.Data.BQL.BqlString.Field<inventoryCD> { }

		#endregion

		#region ItemStatus
		/// <inheritdoc cref="InventoryItem.ItemStatus"/>
		[PXDBString(BqlField = typeof(InventoryItem.itemStatus))]
		[PXUIField(DisplayName = "Item Status")]
		public string ItemStatus { get; set; }
		/// <inheritdoc cref="ItemStatus"/>
		public abstract class itemStatus : PX.Data.BQL.BqlString.Field<itemStatus> { }
		#endregion
	}
}
