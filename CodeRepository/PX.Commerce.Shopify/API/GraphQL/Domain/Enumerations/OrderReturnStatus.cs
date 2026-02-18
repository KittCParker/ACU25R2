#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The order's aggregated return status that's used for display purposes. An order might have multiple returns, so this field communicates the prioritized return status. 
/// </summary>
public static class OrderReturnStatus
{
	/// <summary>
	/// All return shipments from a return in this order were inspected.
	/// </summary>
	public const string InspectionComplete = "INSPECTION_COMPLETE";

	/// <summary>
	/// Some items in the order are being returned.
	/// </summary>
	public const string InProgress = "IN_PROGRESS";

	/// <summary>
	/// No items in the order were returned.
	/// </summary>
	public const string NoReturn = "NO_RETURN";

	/// <summary>
	/// Some items in the order were returned.
	/// </summary>
	public const string Returned = "RETURNED";

	/// <summary>
	/// Some returns in the order were not completed successfully.
	/// </summary>
	public const string ReturnFailed = "RETURN_FAILED";

	/// <summary>
	/// A return was requested for some items in the order.
	/// </summary>
	public const string ReturnRequested = "RETURN_REQUESTED";
}
