using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Statistics.ItemCustomer
{
	using static PXDataFieldAssign.AssignBehavior;

	[PXHidden]
	[Accumulator]
	[PXDisableCloneAttributes]
	public class ItemCustDropShipStats : INItemCustSalesStats
	{
		#region InventoryID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? InventoryID
		{
			get => _InventoryID;
			set => _InventoryID = value;
		}
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region SubItemID
		[SubItem(IsKey = true)]
		[PXDefault]
		public override int? SubItemID
		{
			get => _SubItemID;
			set => _SubItemID = value;
		}
		public new abstract class subItemID : BqlInt.Field<subItemID> { }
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
		#region BAccountID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? BAccountID
		{
			get => _BAccountID;
			set => _BAccountID = value;
		}
		public new abstract class bAccountID : BqlInt.Field<bAccountID> { }
		#endregion

		public class AccumulatorAttribute : INItemCustSalesStatsAccumAttribute
		{
			protected override void PrepareInsertImpl(INItemCustSalesStats stats, PXAccumulatorCollection columns)
			{
				columns.Update<dropShipLastDate>(Maximize);
				columns.Update<dropShipLastUnitPrice>(Replace);
				columns.Update<dropShipLastQty>(Replace);
				columns.Restrict<dropShipLastDate>(PXComp.LEorISNULL, stats.DropShipLastDate);
			}
		}
	}
}
