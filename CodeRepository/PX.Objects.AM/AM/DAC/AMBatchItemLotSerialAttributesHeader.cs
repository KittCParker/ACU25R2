using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using PX.Objects.IN.DAC;
using System;

namespace PX.Objects.AM
{
	/// <exclude/>
	[PXCacheName(nameof(Messages.AMBatchItemLotSerialAttributesHeader))]
	public class AMBatchItemLotSerialAttributesHeader : PXBqlTable, IBqlTable, ILotSerialAttributesHeader
	{
		#region Keys
		public class PK : PrimaryKeyOf<AMBatchItemLotSerialAttributesHeader>.By<docType, batNbr, inventoryID, lotSerialNbr>
		{
			public static AMBatchItemLotSerialAttributesHeader Find(PXGraph graph, string docType, string refNbr, int? inventoryID, string lotSerialNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, docType, refNbr, inventoryID, lotSerialNbr, options);
		}
		public static class FK
		{
			public class AMBatch : AM.AMBatch.PK.ForeignKeyOf<AMBatchItemLotSerialAttributesHeader>.By<docType, batNbr> { }
			public class INItemLotSerialAttributesHeader : IN.DAC.INItemLotSerialAttributesHeader.PK.ForeignKeyOf<AMBatchItemLotSerialAttributesHeader>.By<inventoryID, lotSerialNbr> { }
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<AMBatchItemLotSerialAttributesHeader>.By<inventoryID> { }
		}
		#endregion
		#region DocType
		[PXUIField(DisplayName = AMBatch.docType.DisplayName, Enabled = false)]
		[PXDBString(1, IsFixed = true, IsKey = true)]
		[PXDefault(typeof(AMBatch.docType))]
		[AMDocType.List]
		public virtual String DocType { get; set; }
		public abstract class docType : BqlString.Field<docType> { }
		#endregion
		#region BatNbr
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(AMBatch.batNbr))]
		[PXParent(typeof(FK.AMBatch))]
		[PXUIField(DisplayName = AMBatch.batNbr.DisplayName, Enabled = false)]
		public virtual String BatNbr { get; set; }
		public abstract class batNbr : BqlString.Field<batNbr> { }
		#endregion

		#region InventoryID
		[PXDBInt(IsKey = true)]
		[PXDefault(typeof(AMMTranSplit.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LotSerialNbr
		[LotSerialNbr(IsKey = true)]
		[PXDefault(typeof(INTranSplit.lotSerClassID))]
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
