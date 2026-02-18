using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Statistics.Item
{
	[PXHidden]
	[ItemStatsAccumulator(
		LastCostDateField = typeof(lastCostDate), LastCostField = typeof(lastCost),
		MinCostField = typeof(minCost), MaxCostField = typeof(maxCost),
		QtyOnHandField = typeof(qtyOnHand), TotalCostField = typeof(totalCost))]
	[PXDisableCloneAttributes]
	[PXBreakInheritance]
	public class ItemCost : INItemCost
	{
		#region InventoryID
		[StockItem(IsKey = true, DirtyRead = true)]
		[PXDefault]
		public override int? InventoryID
		{
			get => base.InventoryID;
			set => base.InventoryID = value;
		}
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LastCostSiteID
		[PXInt]
		public virtual int? LastCostSiteID
		{
			get;
			set;
		}
		public new abstract class lastCostSiteID : BqlInt.Field<lastCostSiteID> { }
		#endregion
		#region TranUnitCost
		[PXDecimal]
		public override decimal? TranUnitCost
		{
			get => base.TranUnitCost;
			set => base.TranUnitCost = value;
		}
		public new abstract class tranUnitCost : BqlDecimal.Field<tranUnitCost> { }
		#endregion
	}
}
