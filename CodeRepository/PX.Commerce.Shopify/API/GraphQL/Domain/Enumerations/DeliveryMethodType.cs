#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents possible method types that a delivery method can have.<br/>
/// <seealso href="https://shopify.dev/docs/api/admin-graphql/2024-07/enums/DeliveryMethodType">External documentation.</seealso>
/// </summary>
public static class DeliveryMethodType
{
	/// <summary>
	/// The order is delivered using a local delivery service.
	/// </summary>
	public const string Local = "LOCAL";

	/// <summary>
	/// Non-physical items, no delivery needed.
	/// </summary>
	public const string None = "NONE";

	/// <summary>
	/// The order is delivered to a pickup point.
	/// </summary>
	public const string PickupPoint = "PICKUP_POINT";

	/// <summary>
	/// The order is picked up by the customer.
	/// </summary>
	public const string PickUp = "PICK_UP";

	/// <summary>
	/// In-store sale, no delivery needed.
	/// </summary>
	public const string Retail = "RETAIL";

	/// <summary>
	/// The order is shipped.
	/// </summary>
	public const string Shipping = "SHIPPING";
}
