using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN.Attributes;

namespace PX.Objects.IN.DAC.Projections
{
	/// <exclude/>
	[PXProjection(typeof(Select<InventoryItem>))]
	[PXCacheName(Messages.InventoryItem, PXDacType.Catalogue, CacheGlobal = true)]
	public class InventoryItemLotSerialAttributes : PXBqlTable, IBqlTable
	{
		#region Keys
		public new class PK : PrimaryKeyOf<InventoryItemLotSerialAttributes>.By<inventoryID>
		{
			public static InventoryItemLotSerialAttributes Find(PXGraph graph, int? inventoryID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, inventoryID, options);
		}
		#endregion

		#region InventoryID
		/// <summary>
		/// Database identity.
		/// The unique identifier of the Inventory Item.
		/// </summary>
		[PXDBInt(BqlField = typeof(InventoryItem.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible, Visible = false)]
		[InventoryItemWithLotSerialAttributes]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion

		#region AttributeIdentifiers
		/// <summary>
		/// Array to store attribute identifiers (CSAttribute.attributeID) of lot/serial attributes.
		/// </summary>
		public virtual string[] AttributeIdentifiers { get; set; }
		public abstract class attributeIdentifiers : BqlByteArray.Field<attributeIdentifiers> { }
		#endregion

		#region AttributeRequired
		/// <summary>
		/// Array to store attribute required flag (INItemLotSerialAttribute.required) of lot/serial attributes.
		/// </summary>
		public virtual bool[] AttributeRequired { get; set; }
		public abstract class attributeRequired : BqlByteArray.Field<attributeRequired> { }
		#endregion

		#region AttributeIsActive
		/// <summary>
		/// Array to store attribute required flag (INItemLotSerialAttribute.isActive) of lot/serial attributes.
		/// </summary>
		public virtual bool[] AttributeIsActive { get; set; }
		public abstract class attributeIsActive : BqlByteArray.Field<attributeIsActive> { }
		#endregion

		#region AttributeSortOrder
		/// <summary>
		/// Array to store attribute required flag (INItemLotSerialAttribute.sortOrder) of lot/serial attributes.
		/// </summary>
		public virtual short[] AttributeSortOrder { get; set; }
		public abstract class attributeSortOrder : BqlByteArray.Field<attributeSortOrder> { }
		#endregion
	}
}
