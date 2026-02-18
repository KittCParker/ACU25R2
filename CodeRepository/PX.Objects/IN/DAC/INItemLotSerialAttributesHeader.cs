using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM;
using System;

namespace PX.Objects.IN.DAC
{
	/// <exclude/>
	[PXCacheName(nameof(Messages.INItemLotSerialAttributesHeader))]
	public class INItemLotSerialAttributesHeader : PXBqlTable, PX.Data.IBqlTable, ILotSerialAttributesHeader
	{
		#region Keys
		public class PK : PrimaryKeyOf<INItemLotSerialAttributesHeader>.By<inventoryID, lotSerialNbr>
		{
			public static INItemLotSerialAttributesHeader Find(PXGraph graph, int? inventoryID, string lotSerialNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, inventoryID, lotSerialNbr, options);
		}
		public static class FK
		{
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<INItemLotSerialAttributesHeader>.By<inventoryID> { }
			public class INItemLotSerial : IN.INItemLotSerial.PK.ForeignKeyOf<INItemLotSerialAttributesHeader>.By<inventoryID, lotSerialNbr> { }
		}
		#endregion

		#region InventoryID
		[StockItem(IsKey = true)]
		[PXDefault]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LotSerialNbr
		[PXDefault]
		[LotSerialNbr(IsKey = true)]
		public virtual string LotSerialNbr { get; set; }
		public abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region MfgLotSerialNbr
		[PXDBString(100, IsUnicode = true)]
		[PXUIField(DisplayName = "Manufacturer Lot/Serial Nbr.")]
		public virtual string MfgLotSerialNbr { get; set; }
		public abstract class mfgLotSerialNbr : BqlString.Field<mfgLotSerialNbr> { }
		#endregion
		#region Descr
		/// <summary>
		/// The description of the particular lot\serial item.
		/// </summary>
		[PXDBLocalizableString(Common.Constants.TranDescLength, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String Descr { get; set; }
		public abstract class descr : BqlString.Field<descr> { }
		#endregion
		#region ImageUrl
		/// <summary>
		/// The URL of the image associated with the particular lot\serial item.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Image")]
		[PXAttachedFile(FileTypesCategory.Images)]
		public virtual String ImageUrl { get; set; }
		public abstract class imageUrl : BqlString.Field<imageUrl> { }
		#endregion
		#region Body
		/// <summary>
		/// Rich text description of the particular lot\serial item.
		/// </summary>
		[PXDBLocalizableString(IsUnicode = true)]
		[PXUIField(DisplayName = "Content")]
		public virtual string Body { get; set; }
		public abstract class body : BqlString.Field<body> { }
		#endregion
		#region SalesPrice
		[PXDBPriceCost(true)]
		[CurySymbol]
		[PXUIField(DisplayName = "Sales Price")]
		public virtual Decimal? SalesPrice { get; set; }
		public abstract class salesPrice : PX.Data.BQL.BqlDecimal.Field<salesPrice> { }
		#endregion
		#region RecPrice
		[PXDBPriceCost(true)]
		[CurySymbol]
		[PXUIField(DisplayName = "MSRP")]
		public virtual Decimal? RecPrice { get; set; }
		public abstract class recPrice : PX.Data.BQL.BqlDecimal.Field<recPrice> { }
		#endregion
		#region NoteID
		[PXNote]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : BqlGuid.Field<noteID> { }
		#endregion

		#region System Fields
		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion
		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual String LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion
		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#endregion
	}
}
