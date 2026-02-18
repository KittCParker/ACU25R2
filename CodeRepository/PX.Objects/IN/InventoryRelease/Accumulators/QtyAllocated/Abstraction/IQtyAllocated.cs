namespace PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction
{
	public interface IQtyAllocated : IQtyAllocatedBase
	{
		decimal? QtyINIssues { get; set; }
		decimal? QtyINReceipts { get; set; }
		decimal? QtyPOPrepared { get; set; }
		decimal? QtyPOOrders { get; set; }
		decimal? QtyPOReceipts { get; set; }

		decimal? QtyFSSrvOrdPrepared { get; set; }
		decimal? QtyFSSrvOrdBooked { get; set; }
		decimal? QtyFSSrvOrdAllocated { get; set; }

		decimal? QtySOBackOrdered { get; set; }
		decimal? QtySOPrepared { get; set; }
		decimal? QtySOBooked { get; set; }
		decimal? QtySOShipped { get; set; }
		decimal? QtySOShipping { get; set; }
		decimal? QtyINAssemblySupply { get; set; }
		decimal? QtyINAssemblyDemand { get; set; }
		decimal? QtyInTransitToProduction { get; set; }
		decimal? QtyProductionSupplyPrepared { get; set; }
		decimal? QtyProductionSupply { get; set; }
		decimal? QtyPOFixedProductionPrepared { get; set; }
		decimal? QtyPOFixedProductionOrders { get; set; }
		decimal? QtyProductionDemandPrepared { get; set; }
		decimal? QtyProductionDemand { get; set; }
		decimal? QtyProductionAllocated { get; set; }
		decimal? QtySOFixedProduction { get; set; }
		decimal? QtyProdFixedPurchase { get; set; }
		decimal? QtyProdFixedProduction { get; set; }
		decimal? QtyProdFixedProdOrdersPrepared { get; set; }
		decimal? QtyProdFixedProdOrders { get; set; }
		decimal? QtyProdFixedSalesOrdersPrepared { get; set; }
		decimal? QtyProdFixedSalesOrders { get; set; }
		decimal? QtyINReplaned { get; set; }

		decimal? QtyFixedFSSrvOrd { get; set; }
		decimal? QtyPOFixedFSSrvOrd { get; set; }
		decimal? QtyPOFixedFSSrvOrdPrepared { get; set; }
		decimal? QtyPOFixedFSSrvOrdReceipts { get; set; }

		decimal? QtySOFixed { get; set; }
		decimal? QtyPOFixedOrders { get; set; }
		decimal? QtyPOFixedPrepared { get; set; }
		decimal? QtyPOFixedReceipts { get; set; }
		decimal? QtySODropShip { get; set; }
		decimal? QtyPODropShipOrders { get; set; }
		decimal? QtyPODropShipPrepared { get; set; }
		decimal? QtyPODropShipReceipts { get; set; }
		decimal? QtyInTransitToSO { get; set; }
	}
}
