using PX.Data;
using System;

namespace PX.Objects.IN
{
	[PXProjection(typeof(Select4<INSiteStatusByCostCenter,
		Aggregate<
			Max<INSiteStatusByCostCenter.lastModifiedDateTime,
			Sum<INSiteStatusByCostCenter.qtyAvail,
			GroupBy<INSiteStatusByCostCenter.inventoryID>>>>>))]
	[PXCacheName("Sum of Inventory Qtys by InventoryID with LastModifiedDateTime", PXDacType.History)]
	public class INSiteStatusQtyAggregated : PXBqlTable, PX.Data.IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[Inventory(IsKey = true, BqlField = typeof(INSiteStatusByCostCenter.inventoryID))]
		public virtual Int32? InventoryID { get; set; }
		#endregion

		#region QtyAvail
		public abstract class qtyAvail : PX.Data.BQL.BqlDecimal.Field<qtyAvail> { }
		[PXDBDecimal(BqlField = typeof(INSiteStatusByCostCenter.qtyAvail))]
		[PXUIField(DisplayName = "Qty. Available")]
		public virtual Decimal? QtyAvail { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBDate(BqlField = typeof(INSiteStatusByCostCenter.lastModifiedDateTime))]
		[PXUIField(DisplayName = "Last Modified Date Time")]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
	}
}
