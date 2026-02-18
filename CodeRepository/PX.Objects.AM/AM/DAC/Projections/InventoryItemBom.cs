using PX.Data;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using PX.Data.BQL;

namespace PX.Objects.AM
{
	/// <summary>
	/// Projection of <see cref="InventoryItem"/> with BOM field.
	/// </summary>
	[PXProjection(typeof(Select<InventoryItem>), Persistent = false)]
	[PXHidden]
	public class InventoryItemBom : PXBqlTable, IBqlTable
	{
		#region InventoryID (Key)
		/// <inheritdoc cref="InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="InventoryItem.InventoryID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(InventoryItem.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID")]
		public virtual int? InventoryID { get; set; }

		#endregion
		#region InventoryCD
		/// <inheritdoc cref="InventoryItem.InventoryCD"/>
		public abstract class inventoryCD : BqlString.Field<inventoryCD> { }
		/// <inheritdoc cref="InventoryItem.InventoryCD"/>
		[PXDBString(InputMask = "", IsUnicode = true, PadSpaced = true, BqlField = typeof(InventoryItem.inventoryCD))]
		[PXUIField(DisplayName = "Inventory ID")]
		public virtual string InventoryCD { get; set; }
		#endregion
		#region AMBOMID
		/// <inheritdoc cref="InventoryItemExt.AMBOMID"/>
		public abstract class aMBOMID : PX.Data.BQL.BqlString.Field<aMBOMID> { }
		/// <inheritdoc cref="InventoryItemExt.AMBOMID"/>
		[BomID(DisplayName = "Default BOM ID", BqlField = typeof(InventoryItemExt.aMBOMID))]
		public string AMBOMID { get; set; }
		#endregion
	}
}
