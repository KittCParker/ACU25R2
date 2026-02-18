#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents The request status of a fulfillment order.<br/>
/// <seealso href="https://shopify.dev/docs/api/admin-graphql/2024-07/enums/FulfillmentOrderRequestStatus">External documentation.</seealso>
/// </summary>
public static class FulfillmentOrderRequestStatus
{
	/// <summary>
	/// The fulfillment service accepted the merchant's fulfillment request.
	/// </summary>
	public const string Accepted = "ACCEPTED";

	/// <summary>
	/// The fulfillment service accepted the merchant's fulfillment cancellation request.
	/// </summary>
	public const string CancellationAccepted = "CANCELLATION_ACCEPTED";

	/// <summary>
	/// The fulfillment service rejected the merchant's fulfillment cancellation request.
	/// </summary>
	public const string CancellationRejected = "CANCELLATION_REJECTED";

	/// <summary>
	/// The merchant requested a cancellation of the fulfillment request for this fulfillment order.
	/// </summary>
	public const string CancellationRequested = "CANCELLATION_REQUESTED";

	/// <summary>
	/// The fulfillment service closed the fulfillment order without completing it.
	/// </summary>
	public const string Closed = "CLOSED";

	/// <summary>
	/// The fulfillment service rejected the merchant's fulfillment request.
	/// </summary>
	public const string Rejected = "REJECTED";

	/// <summary>
	/// The merchant requested fulfillment for this fulfillment order.
	/// </summary>
	public const string Submitted = "SUBMITTED";

	/// <summary>
	/// The initial request status for the newly-created fulfillment orders. This is the only valid request status for fulfillment orders that aren't assigned to a fulfillment service.
	/// </summary>
	public const string Unsubmitted = "UNSUBMITTED";
}
