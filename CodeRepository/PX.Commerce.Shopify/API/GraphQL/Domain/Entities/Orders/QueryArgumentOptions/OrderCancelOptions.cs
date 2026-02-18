#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides options to configure the arguments for order Cancel mutation
/// </summary>
public record OrderCancelOptions
{
	/// <summary>
	/// Whether to send a notification to the customer about the order cancellation.
	/// </summary>
	public bool ShouldNotifyCustomer { get; set; } = false;

	/// <summary>
	/// The ID of the order to be canceled.
	/// </summary>
	public required string OrderId { get; set; }

	/// <summary>
	/// The reason for canceling the order.
	/// </summary>
	public string Reason { get; set; } = OrderCancelReason.Other;

	/// <summary>
	/// Whether to refund the amount paid by the customer.
	/// </summary>
	public bool ShouldRefund { get; set; } = true;

	/// <summary>
	/// Whether to restock the inventory committed to the order. For unpaid orders fulfilled from locations that have been deactivated, inventory will not be restocked to the deactivated locations even if this argument is set to true.
	/// </summary>
	public bool ShouldRestock { get; set; } = true;

	/// <summary>
	/// A staff-facing note about the order cancellation. This is not visible to the customer.
	/// </summary>
	public string? StaffNote { get; set; }
}
