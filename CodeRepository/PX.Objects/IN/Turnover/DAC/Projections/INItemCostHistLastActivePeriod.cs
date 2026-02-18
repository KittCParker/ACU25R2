using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.GL;

namespace PX.Objects.IN.Turnover
{
	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<INItemCostHist>
			.Where<INItemCostHist.finPeriodID.IsLess<INTurnoverCalc.fromPeriodID.FromCurrent.Value>>
		.AggregateTo<
			GroupBy<INItemCostHist.inventoryID>,
			GroupBy<INItemCostHist.costSubItemID>,
			GroupBy<INItemCostHist.costSiteID>,
			GroupBy<INItemCostHist.accountID>,
			GroupBy<INItemCostHist.subID>,
			Max<INItemCostHist.finPeriodID>>
		), Persistent = false)]
	public class INItemCostHistLastActivePeriod : PXBqlTable, IBqlTable
	{
		#region InventoryID
		[StockItem(IsKey = true, BqlField = typeof(INItemCostHist.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region CostSubItemID
		[SubItem(IsKey = true, BqlField = typeof(INItemCostHist.costSubItemID))]
		public virtual int? CostSubItemID { get; set; }
		public abstract class costSubItemID : BqlInt.Field<costSubItemID> { }
		#endregion
		#region CostSiteID
		[Site(IsKey = true, BqlField = typeof(INItemCostHist.costSiteID))]
		public virtual int? CostSiteID { get; set; }
		public abstract class costSiteID : BqlInt.Field<costSiteID> { }
		#endregion
		#region AccountID
		[PXDBInt(IsKey = true, BqlField = typeof(INItemCostHist.accountID))]
		public virtual int? AccountID { get; set; }
		public abstract class accountID : BqlInt.Field<accountID> { }
		#endregion
		#region SubID
		[PXDBInt(IsKey = true, BqlField = typeof(INItemCostHist.subID))]
		public virtual int? SubID { get; set; }
		public abstract class subID : BqlInt.Field<subID> { }
		#endregion

		#region LastActiveFinPeriodID
		[FinPeriodID(BqlField = typeof(INItemCostHist.finPeriodID))]
		public virtual string LastActiveFinPeriodID { get; set; }
		public abstract class lastActiveFinPeriodID : BqlString.Field<lastActiveFinPeriodID> { }
		#endregion
	}
}
