using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Runtime.InteropServices;
using PX.Objects.AR;
using PX.SM;

namespace PX.Objects.Portals.SP.DAC
{
	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<InventoryItem>
			.LeftJoin<UploadFileWithData>
				.On<UploadFileWithData.noteID.IsEqual<InventoryItem.noteID>
					.And<UploadFileWithData.name.EndsWith<InventoryItem.imageUrl>>>
			.Where<InventoryItem.itemStatus.IsEqual<InventoryItemStatus.active>>), Persistent = false)]
	public class SPInventoryItemBlobOnly : PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		[PXDBInt(BqlField = typeof(InventoryItem.inventoryID), IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region Data
		//public abstract class data : PX.Data.BQL.BqlByteArray.Field<data> { }
		//[PXDBBinary(BqlField = typeof(UploadFileRevision.blobData))]
		//public virtual Byte[] Data { get; set;}

		protected Byte[] _Data;
		protected Boolean isDataLoaded;
		public virtual Byte[] Data
		{
			[PXDependsOnFields(typeof(blobHandler), typeof(blobData))]
			get
			{
				if (!this.BlobHandler.HasValue)
				{
					return this.BlobData;
				}
				if (!isDataLoaded)
				{
					isDataLoaded = true;
					_Data = PXBlobStorage.Load(BlobHandler.Value);
				}
				return _Data;
			}
		}
		#endregion

		#region BlobData
		public abstract class blobData : PX.Data.BQL.BqlByteArray.Field<blobData> { }
		[PXDBBinary(BqlField = typeof(UploadFileWithData.blobData), DatabaseFieldName = "Data")]
		public virtual Byte[] BlobData { get; set; }
		#endregion

		#region BlobHandler
		public abstract class blobHandler : PX.Data.BQL.BqlGuid.Field<blobHandler> { }
		[PXDBGuid(IsKey = false, BqlField = typeof(UploadFileWithData.blobHandler))]
		public Guid? BlobHandler { get; set; }
		#endregion
	}
}

