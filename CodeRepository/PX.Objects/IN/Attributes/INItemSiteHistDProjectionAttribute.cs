using System;
using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN
{
	public class INItemSiteHistDProjectionAttribute : PXProjectionAttribute
	{
		public INItemSiteHistDProjectionAttribute() : base(typeof(
			SelectFrom<INItemSiteHistByCostCenterD>
			.AggregateTo<
				GroupBy<INItemSiteHistByCostCenterD.siteID>, GroupBy<INItemSiteHistByCostCenterD.inventoryID>,
				GroupBy<INItemSiteHistByCostCenterD.subItemID>, GroupBy<INItemSiteHistByCostCenterD.sDate>,
				Sum<INItemSiteHistByCostCenterD.qtyReceived>, Sum<INItemSiteHistByCostCenterD.qtyIssued>,
				Sum<INItemSiteHistByCostCenterD.qtySales>, Sum<INItemSiteHistByCostCenterD.qtyCreditMemos>,
				Sum<INItemSiteHistByCostCenterD.qtyDropShipSales>, Sum<INItemSiteHistByCostCenterD.qtyTransferIn>,
				Sum<INItemSiteHistByCostCenterD.qtyTransferOut>, Sum<INItemSiteHistByCostCenterD.qtyAssemblyIn>,
				Sum<INItemSiteHistByCostCenterD.qtyAssemblyOut>, Sum<INItemSiteHistByCostCenterD.qtyAdjusted>,
				Sum<INItemSiteHistByCostCenterD.begQty>, Sum<INItemSiteHistByCostCenterD.endQty>,
				Sum<INItemSiteHistByCostCenterD.qtyDebit>, Sum<INItemSiteHistByCostCenterD.qtyCredit>,
				Sum<INItemSiteHistByCostCenterD.costDebit>, Sum<INItemSiteHistByCostCenterD.costCredit>>))
		{
			Persistent = false;
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (INSiteStatusProjectionAttribute.NonFreeStockExists())
				return base.GetSelect(sender);
			else
				return typeof(SelectFrom<INItemSiteHistByCostCenterD>.Where<INItemSiteHistByCostCenterD.costCenterID.IsEqual<CostCenter.freeStock>>);
		}
	}
}
