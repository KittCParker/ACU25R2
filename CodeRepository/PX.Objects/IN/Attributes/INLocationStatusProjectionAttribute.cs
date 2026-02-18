using System;
using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN
{
	public class INLocationStatusProjectionAttribute : PXProjectionAttribute
	{
		public INLocationStatusProjectionAttribute() : base(typeof(
			SelectFrom<INLocationStatusByCostCenter>
			.AggregateTo<
				GroupBy<INLocationStatusByCostCenter.inventoryID>, GroupBy<INLocationStatusByCostCenter.subItemID>, GroupBy<INLocationStatusByCostCenter.siteID>, GroupBy<INLocationStatusByCostCenter.locationID>,
				Sum<INLocationStatusByCostCenter.qtyOnHand>, Sum<INLocationStatusByCostCenter.qtyAvail>,
				Sum<INLocationStatusByCostCenter.qtyHardAvail>, Sum<INLocationStatusByCostCenter.qtyActual>, Sum<INLocationStatusByCostCenter.qtyInTransit>,
				Sum<INLocationStatusByCostCenter.qtyInTransitToSO>, Sum<INLocationStatusByCostCenter.qtyPOPrepared>, Sum<INLocationStatusByCostCenter.qtyPOOrders>,
				Sum<INLocationStatusByCostCenter.qtyPOReceipts>, Sum<INLocationStatusByCostCenter.qtyFSSrvOrdBooked>, Sum<INLocationStatusByCostCenter.qtyFSSrvOrdAllocated>,
				Sum<INLocationStatusByCostCenter.qtyFSSrvOrdPrepared>, Sum<INLocationStatusByCostCenter.qtySOBackOrdered>, Sum<INLocationStatusByCostCenter.qtySOPrepared>,
				Sum<INLocationStatusByCostCenter.qtySOBooked>, Sum<INLocationStatusByCostCenter.qtySOShipped>, Sum<INLocationStatusByCostCenter.qtySOShipping>,
				Sum<INLocationStatusByCostCenter.qtyINIssues>, Sum<INLocationStatusByCostCenter.qtyINReceipts>, Sum<INLocationStatusByCostCenter.qtyINAssemblyDemand>,
				Sum<INLocationStatusByCostCenter.qtyINAssemblySupply>, Sum<INLocationStatusByCostCenter.qtyInTransitToProduction>, Sum<INLocationStatusByCostCenter.qtyProductionSupplyPrepared>,
				Sum<INLocationStatusByCostCenter.qtyProductionSupply>, Sum<INLocationStatusByCostCenter.qtyPOFixedProductionPrepared>, Sum<INLocationStatusByCostCenter.qtyPOFixedProductionOrders>,
				Sum<INLocationStatusByCostCenter.qtyProductionDemandPrepared>, Sum<INLocationStatusByCostCenter.qtyProductionDemand, Sum<INLocationStatusByCostCenter.qtyProductionAllocated,
				Sum<INLocationStatusByCostCenter.qtySOFixedProduction, Sum<INLocationStatusByCostCenter.qtyProdFixedPurchase, Sum<INLocationStatusByCostCenter.qtyProdFixedProduction,
				Sum<INLocationStatusByCostCenter.qtyProdFixedSalesOrdersPrepared, Sum<INLocationStatusByCostCenter.qtyProdFixedProdOrders, Sum<INLocationStatusByCostCenter.qtyProdFixedProdOrdersPrepared,
				Sum<INLocationStatusByCostCenter.qtyProdFixedProdOrders, Sum<INLocationStatusByCostCenter.qtyProdFixedSalesOrdersPrepared, Sum<INLocationStatusByCostCenter.qtyProdFixedSalesOrders,
				Sum<INLocationStatusByCostCenter.qtyFixedFSSrvOrd, Sum<INLocationStatusByCostCenter.qtyPOFixedFSSrvOrd,
				Sum<INLocationStatusByCostCenter.qtyPOFixedFSSrvOrdPrepared, Sum<INLocationStatusByCostCenter.qtyPOFixedFSSrvOrdReceipts,
				Sum<INLocationStatusByCostCenter.qtySOFixed, Sum<INLocationStatusByCostCenter.qtyPOFixedOrders, Sum<INLocationStatusByCostCenter.qtyPOFixedPrepared,
				Sum<INLocationStatusByCostCenter.qtyPOFixedReceipts, Sum<INLocationStatusByCostCenter.qtySODropShip, Sum<INLocationStatusByCostCenter.qtyPODropShipOrders,
				Sum<INLocationStatusByCostCenter.qtyPODropShipPrepared, Sum<INLocationStatusByCostCenter.qtyPODropShipReceipts>>>>>>>>>>>>>>>>>>>>>>>>))
		{
			Persistent = false;
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (INSiteStatusProjectionAttribute.NonFreeStockExists())
				return base.GetSelect(sender);
			else
				return typeof(SelectFrom<INLocationStatusByCostCenter>.Where<INLocationStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>);
		}
	}
}
