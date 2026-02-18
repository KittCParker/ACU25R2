using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Statistics.Item
{
	[PXHidden]
	[ItemStatsAccumulator(
		LastCostDateField = typeof(lastCostDate), LastCostField = typeof(lastCost),
		MinCostField = typeof(minCost), MaxCostField = typeof(maxCost),
		QtyOnHandField = typeof(qtyOnHand), TotalCostField = typeof(totalCost),
		LastPurchasedDateField = typeof(lastPurchaseDate))]
	[PXDisableCloneAttributes]
	public class ItemStats : INItemStats
	{
		#region InventoryID
		[StockItem(IsKey = true, DirtyRead = true)]
		[PXDefault]
		public override int? InventoryID
		{
			get => _InventoryID;
			set => _InventoryID = value;
		}
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region SiteID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? SiteID
		{
			get => _SiteID;
			set => _SiteID = value;
		}
		public new abstract class siteID : BqlInt.Field<siteID> { }
		#endregion
		#region ValMethod
		[PXDBString(1, IsFixed = true)]
		[PXDefault(typeof(SearchFor<InventoryItem.valMethod>.Where<InventoryItem.inventoryID.IsEqual<inventoryID.FromCurrent>>))]
		public override string ValMethod
		{
			get => _ValMethod;
			set => _ValMethod = value;
		}
		public new abstract class valMethod : BqlString.Field<valMethod> { }
		#endregion
	}
}
