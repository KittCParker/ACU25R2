#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the possible values for the <see cref="ProductSetInventoryInput.Name"/>.
/// </summary>
public static class ProductInventoryName
{
	/// <summary>
	/// Holds a constant value for the available inventory.
	/// </summary>
	public const string Available = "available";

	/// <summary>
	/// Holds a constant value for the on-hand inventory.
	/// </summary>
	public const string OnHand = "on_hand";
}
