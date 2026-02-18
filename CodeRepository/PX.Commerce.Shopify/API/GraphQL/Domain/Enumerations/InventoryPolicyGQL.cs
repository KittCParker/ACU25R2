#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the possible values for the inventory policy.
/// </summary>
public static class InventoryPolicyGQL
{
	/// <summary>
	/// Holds a constant value for the inventory policy that means that customers can buy this product variant after it's out of stock.
	/// </summary>
	public const string Continue = "CONTINUE";

	/// <summary>
	/// Holds a constant value for the inventory policy that means that customers can not buy this product variant after it's out of stock.
	/// </summary>
	public const string Deny = "DENY";
}
