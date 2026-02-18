using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;
using PX.Objects.IN.DAC;
using System;

namespace PX.Objects.PO
{
	/// <exclude/>
	[PXCacheName(nameof(Messages.POReceiptItemLotSerialAttributesHeader))]
	public class POReceiptItemLotSerialAttributesHeader : PXBqlTable, IBqlTable, ILotSerialAttributesHeader
	{
		#region Keys
		public class PK : PrimaryKeyOf<POReceiptItemLotSerialAttributesHeader>.By<receiptType, receiptNbr, inventoryID, lotSerialNbr>
		{
			public static POReceiptItemLotSerialAttributesHeader Find(PXGraph graph, string receiptType, string receiptNbr, int? inventoryID, string lotSerialNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, receiptType, receiptNbr, inventoryID, lotSerialNbr, options);
		}
		public static class FK
		{
			public class POReceipt : PX.Objects.PO.POReceipt.PK.ForeignKeyOf<POReceiptItemLotSerialAttributesHeader>.By<receiptType, receiptNbr> { }
			public class INItemLotSerialAttributesHeader : IN.DAC.INItemLotSerialAttributesHeader.PK.ForeignKeyOf<IN.DAC.INRegisterItemLotSerialAttributesHeader>.By<inventoryID, lotSerialNbr> { }
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<POReceiptItemLotSerialAttributesHeader>.By<inventoryID> { }
		}
		#endregion
		#region ReceiptType
		[PXUIField(DisplayName = POReceipt.receiptType.DisplayName, Enabled = false)]
		[PXDBString(POReceipt.receiptType.Length, IsFixed = true, IsKey = true)]
		[PXDefault(typeof(POReceipt.receiptType))]
		[INDocType.List]
		public virtual String ReceiptType { get; set; }
		public abstract class receiptType : BqlString.Field<receiptType> { }
		#endregion
		#region ReceiptNbr
		[PXDBString(POReceipt.receiptNbr.Length, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(POReceipt.receiptNbr))]
		[PXParent(typeof(FK.POReceipt))]
		[PXUIField(DisplayName = POReceipt.receiptNbr.DisplayName, Enabled = false)]
		public virtual String ReceiptNbr { get; set; }
		public abstract class receiptNbr : BqlString.Field<receiptNbr> { }
		#endregion

		#region InventoryID
		[PXDBInt(IsKey = true)]
		[PXDefault(typeof(POReceiptLineSplit.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LotSerialNbr
		[LotSerialNbr(IsKey = true)]
		[PXDefault(typeof(POReceiptLineSplit.lotSerialNbr))]
		public virtual String LotSerialNbr { get; set; }
		public abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region MfgLotSerialNbr
		[PXDBString(100, IsUnicode = true)]
		[PXUIField(DisplayName = "Manufacturer Lot/Serial Nbr.")]
		public virtual string MfgLotSerialNbr { get; set; }
		public abstract class mfgLotSerialNbr : BqlString.Field<mfgLotSerialNbr> { }
		#endregion

		#region System Fields
		#region NoteID
		[PXNote, PXReplaceUDFConfiguration(typeof(INItemLotSerialAttributesHeader))]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : BqlGuid.Field<noteID> { }
		#endregion
		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		#endregion
		#region CreatedByScreenID
		[PXDBCreatedByScreenID]
		public virtual String CreatedByScreenID { get; set; }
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
		public virtual String LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion
		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion
		#endregion
	}
}
