#nullable enable

using System.Threading;
using System.Threading.Tasks;
using PX.Commerce.BigCommerce.API.REST.Inventory;

namespace PX.Commerce.BigCommerce.API.REST;

/// <summary>
/// API wrapper for inventory availability operations.
/// </summary>
public interface IInventoryAvailabilityRestDataProvider
{
	/// <summary>
	/// Override the existing inventory levels for an inventory item at a location. Use absolute adjustments as the
	/// default method for updating inventory. This endpoint batches requests, making them more resource friendly than
	/// the Catalog API. Absolute adjustments have lower complexity than relative adjustments, which synchronize with orders.
	/// </summary>
	/// <param name="request">Request to send to external store.</param>
	/// <param name="token">Token for operation cancellation.</param>
	/// <returns>Result of the operation.</returns>
	Task<AbsoluteAdjustmentResponse> MakeAbsoluteAdjustment(AbsoluteAdjustmentRequest request, CancellationToken token = default);
}
