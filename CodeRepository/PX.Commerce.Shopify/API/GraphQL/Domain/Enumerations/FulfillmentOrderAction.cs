#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the actions that can be taken on a fulfillment order.
/// </summary>
public static class FulfillmentOrderAction
{
	/// <summary>
	/// Cancels a fulfillment order.The corresponding mutation for this action is fulfillmentOrderCancel.
	/// </summary>
	public const string CancelFulfillmentOrder = "CANCEL_FULFILLMENT_ORDER";

	/// <summary>
	/// Creates a fulfillment for selected line items in the fulfillment order.The corresponding mutation for this action is fulfillmentCreate.
	/// </summary>
	public const string CreateFulfillment = "CREATE_FULFILLMENT";

	/// <summary>
	/// Opens an external URL to initiate the fulfillment process outside Shopify.This action should be paired with FulfillmentOrderSupportedAction.externalUrl.
	/// </summary>
	public const string External = "EXTERNAL";

	/// <summary>
	/// Applies a fulfillment hold on an open fulfillment order.The corresponding mutation for this action is fulfillmentOrderHold.
	/// </summary>
	public const string Hold = "HOLD";

	/// <summary>
	/// Marks the fulfillment order as open.The corresponding mutation for this action is fulfillmentOrderOpen.
	/// </summary>
	public const string MarkAsOpen = "MARK_AS_OPEN";

	/// <summary>
	/// Merges a fulfillment order.The corresponding mutation for this action is fulfillmentOrderMerge.
	/// </summary>
	public const string Merge = "MERGE";

	/// <summary>
	/// Moves a fulfillment order.The corresponding mutation for this action is fulfillmentOrderMove.
	/// </summary>
	public const string Move = "MOVE";

	/// <summary>
	/// Releases the fulfillment hold on the fulfillment order.The corresponding mutation for this action is fulfillmentOrderReleaseHold.
	/// </summary>
	public const string ReleaseHold = "RELEASE_HOLD";

	/// <summary>
	/// Sends a cancellation request to the fulfillment service of a fulfillment order.The corresponding mutation for this action is fulfillmentOrderSubmitCancellationRequest.
	/// </summary>
	public const string RequestCancellation = "REQUEST_CANCELLATION";

	/// <summary>
	/// Sends a request for fulfilling selected line items in a fulfillment order to a fulfillment service.The corresponding mutation for this action is fulfillmentOrderSubmitFulfillmentRequest.
	/// </summary>
	public const string RequestFulfillment = "REQUEST_FULFILLMENT";

	/// <summary>
	/// Splits a fulfillment order.The corresponding mutation for this action is fulfillmentOrderSplit.
	/// </summary>
	public const string Split = "SPLIT";
}
