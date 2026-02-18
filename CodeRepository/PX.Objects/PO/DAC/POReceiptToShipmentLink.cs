#nullable enable
using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.SO;

namespace PX.Objects.PO
{
	/// <summary>
	/// Purchase Receipt to Shipment Link
	/// </summary>
	[PXCacheName("Purchase Receipt to Shipment Link")]
	public class POReceiptToShipmentLink : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<POReceiptToShipmentLink>.By<receiptType, receiptNbr, sOShipmentType, sOShipmentNbr, sOOrderType, sOOrderNbr>
		{
			public static POReceiptToShipmentLink Find(PXGraph graph, string receiptType, string receiptNbr, string shipmentType, string shipmentNbr, string sOOrderType, string sOOrderNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, receiptType, receiptNbr, shipmentType, shipmentNbr, sOOrderType, sOOrderNbr, options);
		}
		public static class FK
		{
			public class SOOrderShipment : SO.SOOrderShipment.UK.ForeignKeyOf<POReceiptToShipmentLink>.By<sOShipmentType, sOShipmentNbr, sOOrderType, sOOrderNbr> { }
			public class SOOrder : SO.SOOrder.PK.ForeignKeyOf<POReceiptToShipmentLink>.By<sOOrderType, sOOrderNbr> { }
			public class SOShipment : SO.SOShipment.UK.ForeignKeyOf<POReceiptToShipmentLink>.By<sOShipmentType, sOShipmentNbr> { }
			public class Receipt : POReceipt.PK.ForeignKeyOf<POReceiptToShipmentLink>.By<receiptType, receiptNbr> { }
		}
		#endregion

		#region ReceiptType
		/// <summary>
		/// The type of the purchase receipt.
		/// This field is a part of the compound reference to the purchasing document (<see cref="POReceipt"/>).
		/// The full reference contains the <see cref="receiptType"/> and <see cref="receiptNbr"/> fields.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="POReceiptType.ListAttribute"/>.
		/// </value>
		[PXDBString(2, IsFixed = true, IsKey = true)]
		[PXDefault]
		[POReceiptType.List]
		[PXUIField(DisplayName = "Receipt Type")]
		public virtual String? ReceiptType { get; set; }
		public abstract class receiptType : BqlString.Field<receiptType> { }
		#endregion
		#region ReceiptNbr
		/// <summary>
		/// The number of the purchase receipt.
		/// This field is a part of the compound reference to the purchasing document (<see cref="POReceipt"/>).
		/// The full reference contains the <see cref="receiptType"/> and <see cref="receiptNbr"/> fields. 
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		[PXParent(typeof(FK.Receipt))]
		[PXUIField(DisplayName = "Receipt Nbr.")]
		public virtual String? ReceiptNbr { get; set; }
		public abstract class receiptNbr : BqlString.Field<receiptNbr> { }
		#endregion
		#region SOShipmentType
		/// <summary>
		/// The type of the shipment.
		/// This field is a part of the compound reference to the shipment document (<see cref="SOShipment"/>).
		/// The full reference contains the <see cref="sOShipmentType"/> and <see cref="sOShipmentNbr"/> fields.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="SOShipmentType.ListAttribute"/>.
		/// </value>
		[PXDBString(1, IsFixed = true, IsKey = true)]
		[PXDefault]
		[SOShipmentType.List]
		[PXUIField(DisplayName = "Shipment Type")]
		public virtual String? SOShipmentType { get; set; }
		public abstract class sOShipmentType : BqlString.Field<sOShipmentType> { }
		#endregion
		#region SOShipmentNbr
		/// <summary>
		/// The number of the shipment.
		/// This field is a part of the compound reference to the shipment document (<see cref="SOShipment"/>).
		/// The full reference contains the <see cref="sOShipmentType"/> and <see cref="sOShipmentNbr"/> fields.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		[PXParent(typeof(FK.SOShipment), LeaveChildren = true)]
		[PXUIField(DisplayName = "Shipment Nbr.")]
		public virtual String? SOShipmentNbr { get; set; }
		public abstract class sOShipmentNbr : BqlString.Field<sOShipmentNbr> { }
		#endregion
		#region SOOrderType
		/// <summary>
		/// The type of the sales order.
		/// This field is a part of the compound reference to the sales order document (<see cref="SOOrder"/>).
		/// The full reference contains the <see cref="sOOrderType"/> and <see cref="sOOrderNbr"/> fields.
		/// </summary>
		[PXDBString(2, IsFixed = true, IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Sales Order Type")]
		public virtual String? SOOrderType { get; set; }
		public abstract class sOOrderType : BqlString.Field<sOOrderType> { }
		#endregion
		#region SOOrderNbr
		/// <summary>
		/// The number of the sales order.
		/// This field is a part of the compound reference to the sales order document (<see cref="SOOrder"/>).
		/// The full reference contains the <see cref="sOOrderType"/> and <see cref="sOOrderNbr"/> fields.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		[PXParent(typeof(FK.SOOrder), LeaveChildren = true)]
		[PXUIField(DisplayName = "Sales Order Nbr.")]
		public virtual String? SOOrderNbr { get; set; }
		public abstract class sOOrderNbr : BqlString.Field<sOOrderNbr> { }
		#endregion

		#region Audit Fields
		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		#endregion
		#region CreatedByScreenID
		[PXDBCreatedByScreenID]
		public virtual String? CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		#endregion
		#region CreatedDateTime
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		#endregion
		#region LastModifiedByID
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		#endregion
		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual String? LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion
		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#region tstamp
		[PXDBTimestamp]
		public virtual Byte[]? tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion
		#endregion
	}
}
