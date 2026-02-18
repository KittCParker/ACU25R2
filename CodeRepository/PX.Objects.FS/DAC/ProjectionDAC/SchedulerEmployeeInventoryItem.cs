using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	#region PXProjection
	[Serializable]
	[PXProjection(typeof(SelectFrom<InventoryItem>))]
	#endregion
	[PXCacheName(TX.TableName.EmployeeInventoryItem)]
	public class SchedulerEmployeeInventoryItem : PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(InventoryItem.inventoryID))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_SERVICE_TYPE)]
		[PXRestrictor(typeof(Where<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>
			.And<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>
			.And<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.noSales>>>),
			IN.Messages.InventoryItemIsInStatus, typeof(InventoryItem.itemStatus))]
		[PXRestrictor(typeof(Where<InventoryItem.itemType.IsEqual<INItemTypes.serviceItem>>),
			TX.CalendarMessages.WARNING_INVENTORY_ITEM_MUST_BE_SERVICE_TYPE)]
		[PXSelector(typeof(SearchFor<InventoryItem.inventoryID>),
			new Type[] { typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), typeof(InventoryItem.itemClassID) },
			SubstituteKey = typeof(InventoryItem.inventoryCD),
			DescriptionField = typeof(InventoryItem.descr))]
		public virtual Int32? InventoryID { get; set; }
		#endregion
		#region InventoryCD
		public abstract class inventoryCD : PX.Data.BQL.BqlString.Field<inventoryCD> { }
		[PXDBString(BqlField = typeof(InventoryItem.inventoryCD))]
		public virtual String InventoryCD { get; set; }
		#endregion
		#region ItemStatus
		public abstract class itemStatus : PX.Data.BQL.BqlString.Field<itemStatus> { }
		[PXDBString(BqlField = typeof(InventoryItem.itemStatus))]
		public virtual String ItemStatus { get; set; }
		#endregion
		#region ItemType
		public abstract class itemType : PX.Data.BQL.BqlString.Field<itemType> { }
		[PXDBString(BqlField = typeof(InventoryItem.itemType))]
		public virtual String ItemType { get; set; }
		#endregion
	}
}
