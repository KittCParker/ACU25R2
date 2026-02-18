using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CS;
using PX.Objects.IN.Matrix.Attributes;
using System;
using System.Diagnostics;

namespace PX.Objects.IN
{
	/// <exclude/>
	[DebuggerDisplay("[{AttributeID}, {InventoryID}]")]
	[PXCacheName(Messages.ItemLotSerialAttribute)]
	public class INItemLotSerialAttribute : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<INItemLotSerialAttribute>.By<inventoryID, attributeID>
		{
			public static INItemLotSerialAttribute Find(PXGraph graph, int? inventoryID, string attributeID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, inventoryID, attributeID, options);
		}

		public static class FK
		{
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<INItemLotSerialAttribute>.By<inventoryID> { }
			public class Attribute : CS.CSAttribute.PK.ForeignKeyOf<INItemLotSerialAttribute>.By<attributeID> { }
		}
		#endregion

		#region InventoryID
		[PXDBInt(IsKey = true)]
		[PXParent(typeof(FK.InventoryItem))]
		[PXDBDefault(typeof(InventoryItem.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : Data.BQL.BqlInt.Field<inventoryID> { }
		#endregion
		#region AttributeID
		[PXDBString(10, IsUnicode = true, IsKey = true, InputMask = ">aaaaaaaaaa")]
		[PXDefault]
		[PXUIField(DisplayName = "Attribute ID", Visibility = PXUIVisibility.SelectorVisible)]
		[PXSelector(typeof(Search<CSAttribute.attributeID,
			Where<CSAttribute.attributeID, NotEqual<MatrixAttributeSelectorAttribute.dummyAttributeName>>>))]
		public virtual string AttributeID { get; set; }
		public abstract class attributeID : Data.BQL.BqlString.Field<attributeID> { }
		#endregion
		#region SortOrder
		[PXDBShort]
		[PXUIField(DisplayName = "Sort Order", Visible = false)]
		public virtual short? SortOrder { get; set; }
		public abstract class sortOrder : Data.BQL.BqlShort.Field<sortOrder> { }
		#endregion
		#region Required
		[PXDBBool]
		[PXDefault(false, typeof(
			Search<INLotSerClassAttribute.required,
				Where<INLotSerClassAttribute.attributeID, Equal<Current<attributeID>>,
				And<INLotSerClassAttribute.lotSerClassID, Equal<Current<InventoryItem.lotSerClassID>>>>>))]
		[PXUIField(DisplayName = "Required", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual bool? Required { get; set; }
		public abstract class required : Data.BQL.BqlBool.Field<required> { }
		#endregion
		#region IsActive
		[PXDBBool]
		[PXDefault(true, typeof(
			Search<INLotSerClassAttribute.isActive,
				Where<INLotSerClassAttribute.attributeID, Equal<Current<attributeID>>,
				And<INLotSerClassAttribute.lotSerClassID, Equal<Current<InventoryItem.lotSerClassID>>>>>))]
		[PXUIField(DisplayName = "Active")]
		public virtual bool? IsActive { get; set; }
		public abstract class isActive : Data.BQL.BqlBool.Field<isActive> { }
		#endregion
		#region LotSerialNbr
		[PXString(INLotSerialStatusByCostCenter.lotSerialNbr.Length, IsUnicode = true)]
		public virtual string LotSerialNbr { get; set; }
		public abstract class lotSerialNbr : Data.BQL.BqlString.Field<lotSerialNbr> { }
		#endregion

		#region System Columns
		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual byte[] tstamp { get; set; }
		public abstract class Tstamp : Data.BQL.BqlByteArray.Field<Tstamp> { }
		#endregion
		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion
		#region CreatedByScreenID
		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion
		#region CreatedDateTime
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion
		#region LastModifiedByID
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		#endregion
		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		#endregion
		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#endregion
	}
}
