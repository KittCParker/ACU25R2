namespace PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction
{
	public interface IQtyAllocatedBase
	{
		bool? NegQty { get; }
		bool? InclQtyAvail { get; }

		bool? InclQtyFSSrvOrdPrepared { get; }
		bool? InclQtyFSSrvOrdBooked { get; }
		bool? InclQtyFSSrvOrdAllocated { get; }

		bool? InclQtySOReverse { get; }
		bool? InclQtySOBackOrdered { get; }
		bool? InclQtySOPrepared { get; }
		bool? InclQtySOBooked { get; }
		bool? InclQtySOShipped { get; }
		bool? InclQtySOShipping { get; }
		bool? InclQtyPOPrepared { get; }
		bool? InclQtyPOOrders { get; }
		bool? InclQtyFixedSOPO { get; }
		bool? InclQtyPOReceipts { get; }
		bool? InclQtyInTransit { get; }
		bool? InclQtyINIssues { get; }
		bool? InclQtyINReceipts { get; }
		bool? InclQtyPOFixedReceipt { get; }
		bool? InclQtyINAssemblySupply { get; }
		bool? InclQtyINAssemblyDemand { get; }
		bool? InclQtyProductionDemandPrepared { get; }
		bool? InclQtyProductionDemand { get; }
		bool? InclQtyProductionAllocated { get; }
		bool? InclQtyProductionSupplyPrepared { get; }
		bool? InclQtyProductionSupply { get; }
		decimal? QtyOnHand { get; set; }
		decimal? QtyAvail { get; set; }
		decimal? QtyHardAvail { get; set; }
		decimal? QtyActual { get; set; }
		decimal? QtyNotAvail { get; set; }
		decimal? QtyInTransit { get; set; }
	}
}
