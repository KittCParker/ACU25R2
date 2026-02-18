#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The name of quantities to be changed
/// </summary>
public static class InventoryChangeTypeName
{
	/// <summary>
	/// The name of quantities to be changed. The only accepted values are: available or on_hand.
	/// </summary>
	public const string Available = "available";

	/// <summary>
	/// The name of quantities to be changed. The only accepted values are: available or on_hand.
	/// </summary>
	public const string OnHand = "on_hand";
}
