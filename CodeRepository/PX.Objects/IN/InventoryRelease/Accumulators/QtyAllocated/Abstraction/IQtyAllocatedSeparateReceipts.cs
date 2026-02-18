namespace PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction
{
	public interface IQtyAllocatedSeparateReceipts : IQtyAllocatedBase
	{
		decimal? QtyOnReceipt { get; set; }
	}
}
