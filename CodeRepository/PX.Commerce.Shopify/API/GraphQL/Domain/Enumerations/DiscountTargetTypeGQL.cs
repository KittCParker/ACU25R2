#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the discount is applied on line items or shipping lines.<br/>
/// <seealso href="https://shopify.dev/docs/api/admin-graphql/2025-04/enums/DiscountApplicationTargetType">External documentation.</seealso>
/// </summary>
public static class DiscountTargetTypeGQL
{
	/// <summary>
	/// The discount applies onto line items.
	/// </summary>
	public const string LineItem = "LINE_ITEM";

	/// <summary>
	/// The discount applies onto shipping lines.
	/// </summary>
	public const string ShippingLine = "SHIPPING_LINE";
}
