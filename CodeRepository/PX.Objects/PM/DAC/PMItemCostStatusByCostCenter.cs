using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PM.DAC
{
	/// <summary>
	/// The item cost statuses aggregated by the cost center ID, inventory ID, and warehouse ID.
	/// </summary>
	[PXCacheName("Item Cost Status by Cost Center")]
	[PXProjection(typeof(
		SelectFrom<INCostStatus>
		.InnerJoin<INCostCenter>.On<INCostCenter.costCenterID.IsEqual<INCostStatus.costSiteID>>
		.AggregateTo<
			GroupBy<INCostStatus.costSiteID>, GroupBy<INCostStatus.inventoryID>, GroupBy<INCostStatus.siteID>,
			Sum<INCostStatus.qtyOnHand>, Sum<INCostStatus.totalCost>>
		))]
	public class PMItemCostStatusByCostCenter : PXBqlTable, IBqlTable, ICostStatus
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="INCostStatus.InventoryID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(INCostStatus.inventoryID))]
		[PXDefault()]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region CostCenterID
		public abstract class costCenterID : PX.Data.BQL.BqlInt.Field<costCenterID> { }

		/// <inheritdoc cref="INCostCenter.CostCenterID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(INCostCenter.costCenterID))]
		public virtual int? CostCenterID { get; set; }
		#endregion

		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		/// <inheritdoc cref="INCostStatus.SiteID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(INCostStatus.siteID))]
		public virtual int? SiteID { get; set; }
		#endregion

		#region QtyOnHand
		public abstract class qtyOnHand : PX.Data.BQL.BqlDecimal.Field<qtyOnHand> { }

		/// <inheritdoc cref="INCostStatus.QtyOnHand"/>
		[PXDBQuantity(BqlField = typeof(INCostStatus.qtyOnHand))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? QtyOnHand { get; set; }

		#endregion

		#region TotalCost
		public abstract class totalCost : PX.Data.BQL.BqlDecimal.Field<totalCost> { }

		/// <inheritdoc cref="INCostStatus.TotalCost"/>
		[PXDBPriceCost(BqlField = typeof(INCostStatus.totalCost))]
		public virtual decimal? TotalCost { get; set; }
		#endregion
	}
}
