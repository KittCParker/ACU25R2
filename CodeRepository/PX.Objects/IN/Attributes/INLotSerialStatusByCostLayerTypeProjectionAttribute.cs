using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.IN.Attributes
{
	public class INLotSerialStatusByCostLayerTypeProjectionAttribute : PXProjectionAttribute
	{
		public INLotSerialStatusByCostLayerTypeProjectionAttribute() : base(typeof(
			SelectFrom<INLotSerialStatusByCostCenter>
			.LeftJoin<INCostCenter>.On<INLotSerialStatusByCostCenter.costCenterID.IsEqual<INCostCenter.costCenterID>>
			.AggregateTo<GroupBy<INLotSerialStatusByCostCenter.inventoryID>, GroupBy<INLotSerialStatusByCostCenter.subItemID>, GroupBy<INLotSerialStatusByCostCenter.siteID>,
				GroupBy<INLotSerialStatusByCostCenter.locationID>, GroupBy<INLotSerialStatusByCostCenter.lotSerialNbr>, GroupBy<INCostCenter.costLayerType>,
				Sum<INLotSerialStatusByCostCenter.qtyOnHand>, Sum<INLotSerialStatusByCostCenter.qtyAvail>,
				Sum<INLotSerialStatusByCostCenter.qtyHardAvail>, Sum<INLotSerialStatusByCostCenter.qtyActual>,
				Sum<INLotSerialStatusByCostCenter.qtyInTransit>, Sum<INLotSerialStatusByCostCenter.qtyInTransitToSO>,
				Sum<INLotSerialStatusByCostCenter.qtyPOPrepared>, Sum<INLotSerialStatusByCostCenter.qtyPOOrders>,
				Sum<INLotSerialStatusByCostCenter.qtyPOReceipts>, Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdBooked>,
				Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdAllocated>, Sum<INLotSerialStatusByCostCenter.qtyFSSrvOrdPrepared>,
				Sum<INLotSerialStatusByCostCenter.qtySOBackOrdered>, Sum<INLotSerialStatusByCostCenter.qtySOPrepared>,
				Sum<INLotSerialStatusByCostCenter.qtySOBooked>, Sum<INLotSerialStatusByCostCenter.qtySOShipped>,
				Sum<INLotSerialStatusByCostCenter.qtySOShipping>, Sum<INLotSerialStatusByCostCenter.qtyINIssues>,
				Sum<INLotSerialStatusByCostCenter.qtyINReceipts>, Sum<INLotSerialStatusByCostCenter.qtyINAssemblyDemand>,
				Sum<INLotSerialStatusByCostCenter.qtyINAssemblySupply>>))
		{
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (INSiteStatusProjectionAttribute.NonFreeStockExists())
				return base.GetSelect(sender);
			else
				return typeof(SelectFrom<INLotSerialStatusByCostCenter>.
					LeftJoin<INCostCenter>.On<int1.IsEqual<int0>>.
					Where<INLotSerialStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>);
		}
	}
}
