using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.IN.InventoryRelease.Accumulators.ItemHistory
{
	[PXHidden]
	[Accumulator]
	[PXDisableCloneAttributes]
	public class ItemCustSalesHist : INItemCustSalesHist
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
		#region CostSubItemID
		[SubItem(IsKey = true)]
		[PXDefault]
		public override int? CostSubItemID
		{
			get => _CostSubItemID;
			set => _CostSubItemID = value;
		}
		public new abstract class costSubItemID : BqlInt.Field<costSubItemID> { }
		#endregion
		#region CostSiteID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? CostSiteID
		{
			get => _CostSiteID;
			set => _CostSiteID = value;
		}
		public new abstract class costSiteID : BqlInt.Field<costSiteID> { }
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
		#region FinPeriodID
		[PXDBString(6, IsKey = true, IsFixed = true)]
		[PXDefault]
		public override string FinPeriodID
		{
			get => _FinPeriodID;
			set => _FinPeriodID = value;
		}
		public new abstract class finPeriodID : BqlString.Field<finPeriodID> { }
		#endregion

		public class AccumulatorAttribute : PXAccumulatorAttribute
		{
			public AccumulatorAttribute() : base(
				Run<finYtdSales>().WithOwnValue(),
				Run<finYtdCreditMemos>().WithOwnValue(),
				Run<finYtdDropShipSales>().WithOwnValue(),
				Run<finYtdCOGS>().WithOwnValue(),
				Run<finYtdCOGSCredits>().WithOwnValue(),
				Run<finYtdCOGSDropShips>().WithOwnValue(),
				Run<finYtdQtySales>().WithOwnValue(),
				Run<finYtdQtyCreditMemos>().WithOwnValue(),
				Run<finYtdQtyDropShipSales>().WithOwnValue(),

				Run<tranYtdSales>().WithOwnValue(),
				Run<tranYtdCreditMemos>().WithOwnValue(),
				Run<tranYtdDropShipSales>().WithOwnValue(),
				Run<tranYtdCOGS>().WithOwnValue(),
				Run<tranYtdCOGSCredits>().WithOwnValue(),
				Run<tranYtdCOGSDropShips>().WithOwnValue(),
				Run<tranYtdQtySales>().WithOwnValue(),
				Run<tranYtdQtyCreditMemos>().WithOwnValue(),
				Run<tranYtdQtyDropShipSales>().WithOwnValue())
			{ }

			protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
			{
				if (!base.PrepareInsert(cache, row, columns))
					return false;

				ItemCustSalesHist hist = (ItemCustSalesHist)row;

				columns.RestrictPast<finPeriodID>(PXComp.GE, hist.FinPeriodID.Substring(0, 4) + "01");
				columns.RestrictFuture<finPeriodID>(PXComp.LE, hist.FinPeriodID.Substring(0, 4) + "99");

				return true;
			}
		}
	}
}
