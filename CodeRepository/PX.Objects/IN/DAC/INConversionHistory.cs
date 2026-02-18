using PX.Data;
using System;

namespace PX.Objects.IN.DAC
{
	[PXCacheName(Messages.INConversionHistory)]
	public class INConversionHistory : PXBqlTable, IBqlTable
	{
		#region HistoryID
		public abstract class historyID : PX.Data.BQL.BqlInt.Field<historyID> { }
		[PXDBIdentity(IsKey = true)]
		public virtual Int32? HistoryID
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDefault]
		[PXDBInt]
		public virtual Int32? InventoryID
		{
			get;
			set;
		}
		#endregion
		#region IsStockItem
		public abstract class isStockItem : PX.Data.BQL.BqlBool.Field<isStockItem> { }
		[PXDefault]
		[PXDBBool]
		public virtual bool? IsStockItem
		{
			get;
			set;
		}
		#endregion
		#region StartedDateTime
		public abstract class startedDateTime : PX.Data.BQL.BqlDateTime.Field<startedDateTime> { }
		[PXDBDateAndTime(UseTimeZone = false)]
		public virtual DateTime? StartedDateTime
		{
			get;
			set;
		}
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID()]
		public virtual String CreatedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion
	}
}
