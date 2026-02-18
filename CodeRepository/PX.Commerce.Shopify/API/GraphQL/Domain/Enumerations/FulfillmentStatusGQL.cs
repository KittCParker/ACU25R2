#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the status of the fulfillment.
/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/enums/FulfillmentStatus"/>
/// </summary>
public static class FulfillmentStatusGQL
{
	/// <summary>
	/// The fulfillment was canceled.
	/// </summary>
	public const string Cancelled = "CANCELLED";

	/// <summary>
	/// There was an error with the fulfillment request.
	/// </summary>
	public const string Error = "ERROR";

	/// <summary>
	/// The fulfillment request failed.
	/// </summary>
	public const string Failure = "FAILURE";

	/// <summary>
	/// The fulfillment was completed successfully.
	/// </summary>
	public const string Success = "SUCCESS";
}

