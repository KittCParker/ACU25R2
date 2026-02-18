using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.IN.RelatedItems.DAC
{
	/// <summary>
	/// Represents Related Items Feedback for stock- and non-stock- items.
	/// The records of this type are created when a user approves/deletes ML suggestion.
	/// The records of this type should be exported to an external system.
	/// </summary>
	[PXCacheName(Messages.INRelatedInventoryUserFeedback, PXDacType.Catalogue)]
	public class INRelatedInventoryUserFeedback : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<INRelatedInventoryUserFeedback>.By<inventoryID, relatedInventoryID>
		{
			public static INRelatedInventoryUserFeedback Find(PXGraph graph, int? inventoryID, int? relatedInventoryID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, inventoryID, relatedInventoryID, options);
		}
		public static class FK
		{
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<INRelatedInventoryUserFeedback>.By<inventoryID> { }
			public class RelatedInventoryItem : IN.InventoryItem.PK.ForeignKeyOf<INRelatedInventoryUserFeedback>.By<relatedInventoryID> { }
		}
		#endregion

		#region InventoryID
		/// <exclude/>
		[PXDBInt(IsKey = true)]
		[PXParent(typeof(FK.InventoryItem))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion

		#region RelatedInventoryID
		/// <exclude/>
		[PXDBInt(IsKey = true)]
		[PXParent(typeof(FK.InventoryItem))]
		public virtual int? RelatedInventoryID { get; set; }
		public abstract class relatedInventoryID : BqlInt.Field<relatedInventoryID> { }
		#endregion

		#region IsCrossSell
		/// <exclude/>
		[PXDBBool]
		public virtual bool? IsCrossSell { get; set; }
		public abstract class isCrossSell : BqlBool.Field<isCrossSell> { }
		#endregion

		#region System fields

		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion

		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion

		#endregion
	}
}
