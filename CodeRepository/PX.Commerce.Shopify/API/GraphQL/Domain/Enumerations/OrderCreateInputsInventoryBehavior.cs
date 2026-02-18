#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The behaviour to use when updating inventory.
/// </summary>
public static class OrderCreateInputsInventoryBehavior
{
	/// <summary>
	/// Do not claim inventory.
	/// </summary>
	public const string Bypass = "BYPASS";

	/// <summary>
	/// Ignore the product's inventory policy and claim inventory.
	/// </summary>
	public const string DecrementIgnoringPolicy = "DECREMENT_IGNORING_POLICY";

	/// <summary>
	/// Follow the product's inventory policy and claim inventory, if possible.
	/// </summary>
	public const string DecrementObeyingPolicy = "DECREMENT_OBEYING_POLICY";
}
