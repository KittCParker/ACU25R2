using System;
using PX.Data;

namespace PX.Objects.IN
{
	/// <exclude/>
	[System.SerializableAttribute()]
	[PXCacheName(Messages.INItemSiteHistByLatestSDate)]
	[PXProjection(typeof(Select4<INItemSiteHistDay,
	Where<INItemSiteHistDay.sDate, LessEqual<CurrentValue<InventoryTranHistEnqFilter.startDate>>>,
		Aggregate<GroupBy<INItemSiteHistDay.inventoryID,
			GroupBy<INItemSiteHistDay.subItemID,
			GroupBy<INItemSiteHistDay.siteID,
			GroupBy<INItemSiteHistDay.locationID,
			Max<INItemSiteHistDay.sDate>>>>>>>))]
	public partial class INItemSiteHistByLatestSDate : PXBqlTable, PX.Data.IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID>
		{
		}
		protected Int32? _InventoryID;
		[StockItem(IsKey = true, BqlField = typeof(INItemSiteHistDay.inventoryID))]
		[PXDefault()]
		public virtual Int32? InventoryID
		{
			get
			{
				return this._InventoryID;
			}
			set
			{
				this._InventoryID = value;
			}
		}
		#endregion
		#region SubItemID
		public abstract class subItemID : PX.Data.BQL.BqlInt.Field<subItemID>
		{
		}
		protected Int32? _SubItemID;
		[SubItem(IsKey = true, BqlField = typeof(INItemSiteHistDay.subItemID))]
		[PXDefault()]
		public virtual Int32? SubItemID
		{
			get
			{
				return this._SubItemID;
			}
			set
			{
				this._SubItemID = value;
			}
		}
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID>
		{
		}
		protected Int32? _SiteID;
		[Site(IsKey = true, BqlField = typeof(INItemSiteHistDay.siteID))]
		[PXDefault()]
		public virtual Int32? SiteID
		{
			get
			{
				return this._SiteID;
			}
			set
			{
				this._SiteID = value;
			}
		}
		#endregion
		#region LocationID
		public abstract class locationID : PX.Data.BQL.BqlInt.Field<locationID>
		{
		}
		protected Int32? _LocationID;
		[IN.Location(typeof(siteID), IsKey = true, BqlField = typeof(INItemSiteHistDay.locationID))]
		[PXDefault()]
		public virtual Int32? LocationID
		{
			get
			{
				return this._LocationID;
			}
			set
			{
				this._LocationID = value;
			}
		}
		#endregion
		#region LastActivityDate
		public abstract class lastActivityDate : PX.Data.BQL.BqlDateTime.Field<lastActivityDate>
		{
		}
		protected DateTime? _LastActivityDate;
		[PXDBDate(BqlField = typeof(INItemSiteHistDay.sDate))]
		public virtual DateTime? LastActivityDate
		{
			get
			{
				return this._LastActivityDate;
			}
			set
			{
				this._LastActivityDate = value;
			}
		}
		#endregion
	}
}
