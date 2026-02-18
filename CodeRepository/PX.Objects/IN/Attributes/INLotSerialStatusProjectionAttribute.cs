using System;
using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN
{
	public class INLotSerialStatusProjectionAttribute : PXProjectionAttribute
	{
		public INLotSerialStatusProjectionAttribute() : base(typeof(
			SelectFrom<INLotSerialStatusByCostCenter>
			.InnerJoin<INItemLotSerial>.On<INLotSerialStatusByCostCenter.FK.ItemLotSerial>
			.AggregateTo<
				GroupBy<INLotSerialStatusByCostCenter.inventoryID>, GroupBy<INLotSerialStatusByCostCenter.subItemID>, GroupBy<INLotSerialStatusByCostCenter.siteID>,
				GroupBy<INLotSerialStatusByCostCenter.locationID>, GroupBy<INLotSerialStatusByCostCenter.lotSerialNbr>,
				Sum<INLotSerialStatusByCostCenter.qtyOnHand>, Sum<INLotSerialStatusByCostCenter.qtyAvail>,
				Sum<INLotSerialStatusByCostCenter.qtyHardAvail>, Sum<INLotSerialStatusByCostCenter.qtyActual>, Sum<INLotSerialStatusByCostCenter.qtyInTransit>,
				Sum<INLotSerialStatusByCostCenter.qtyInTransitToSO>, Sum<INLotSerialStatusByCostCenter.qtyPOPrepared>, Sum<INLotSerialStatusByCostCenter.qtyPOOrders>,
				Sum<INLotSerialStatusByCostCenter.qtyPOReceipts>, Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdBooked>, Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdAllocated>,
				Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdPrepared>, Sum<INLotSerialStatusByCostCenter.qtySOBackOrdered>, Sum<INLotSerialStatusByCostCenter.qtySOPrepared>,
				Sum<INLotSerialStatusByCostCenter.qtySOBooked>, Sum<INLotSerialStatusByCostCenter.qtySOShipped>, Sum<INLotSerialStatusByCostCenter.qtySOShipping>,
				Sum<INLotSerialStatusByCostCenter.qtyINIssues>, Sum<INLotSerialStatusByCostCenter.qtyINReceipts>, Sum<INLotSerialStatusByCostCenter.qtyINAssemblyDemand>,
				Sum<INLotSerialStatusByCostCenter.qtyINAssemblySupply>, Sum<INLotSerialStatusByCostCenter.qtyInTransitToProduction>, Sum<INLotSerialStatusByCostCenter.qtyProductionSupplyPrepared>,
				Sum<INLotSerialStatusByCostCenter.qtyProductionSupply>, Sum<INLotSerialStatusByCostCenter.qtyPOFixedProductionPrepared>, Sum<INLotSerialStatusByCostCenter.qtyPOFixedProductionOrders>,
				Sum<INLotSerialStatusByCostCenter.qtyProductionDemandPrepared, Sum<INLotSerialStatusByCostCenter.qtyProductionDemand, Sum<INLotSerialStatusByCostCenter.qtyProductionAllocated,
				Sum<INLotSerialStatusByCostCenter.qtySOFixedProduction, Sum<INLotSerialStatusByCostCenter.qtyProdFixedPurchase, Sum<INLotSerialStatusByCostCenter.qtyProdFixedProduction,
				Sum<INLotSerialStatusByCostCenter.qtyProdFixedSalesOrdersPrepared, Sum<INLotSerialStatusByCostCenter.qtyProdFixedProdOrders, Sum<INLotSerialStatusByCostCenter.qtyProdFixedProdOrdersPrepared,
				Sum<INLotSerialStatusByCostCenter.qtyProdFixedProdOrders, Sum<INLotSerialStatusByCostCenter.qtyProdFixedSalesOrdersPrepared, Sum<INLotSerialStatusByCostCenter.qtyProdFixedSalesOrders,
				Sum<INLotSerialStatusByCostCenter.qtyFixedFSSrvOrd, Sum<INLotSerialStatusByCostCenter.qtyPOFixedFSSrvOrd,
				Sum<INLotSerialStatusByCostCenter.qtyPOFixedFSSrvOrdPrepared, Sum<INLotSerialStatusByCostCenter.qtyPOFixedFSSrvOrdReceipts,
				Sum<INLotSerialStatusByCostCenter.qtySOFixed, Sum<INLotSerialStatusByCostCenter.qtyPOFixedOrders, Sum<INLotSerialStatusByCostCenter.qtyPOFixedPrepared,
				Sum<INLotSerialStatusByCostCenter.qtyPOFixedReceipts, Sum<INLotSerialStatusByCostCenter.qtySODropShip, Sum<INLotSerialStatusByCostCenter.qtyPODropShipOrders,
				Sum<INLotSerialStatusByCostCenter.qtyPODropShipPrepared, Sum<INLotSerialStatusByCostCenter.qtyPODropShipReceipts,
				Min<INLotSerialStatusByCostCenter.receiptDate>>>>>>>>>>>>>>>>>>>>>>>>>>))
		{
			Persistent = false;
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (INSiteStatusProjectionAttribute.NonFreeStockExists())
				return base.GetSelect(sender);
			else
				return typeof(SelectFrom<INLotSerialStatusByCostCenter>
					.InnerJoin<INItemLotSerial>.On<INLotSerialStatusByCostCenter.FK.ItemLotSerial>
					.Where<INLotSerialStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>);
		}
	}
}
