#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A discount code applied to the order.
/// </summary>
public class OrderCreateDiscountCodeInput
{
	/// <summary>
	/// A free shipping discount code applied to the shipping on an order.
	/// </summary>
	[JsonProperty("freeShippingDiscountCode", NullValueHandling = NullValueHandling.Ignore)]
	public OrderCreateFreeShippingDiscountCodeAttributesInput? FreeShippingDiscountCode { get; set; }

	/// <summary>
	/// A fixed amount discount code applied to the line items on the order.
	/// </summary>
	[JsonProperty("itemFixedDiscountCode", NullValueHandling = NullValueHandling.Ignore)]
	public OrderCreateFixedDiscountCodeAttributesInput? ItemFixedDiscountCode { get; set; }

	/// <summary>
	/// A percentage discount code applied to the line items on the order.
	/// </summary>
	[JsonProperty("itemPercentageDiscountCode", NullValueHandling = NullValueHandling.Ignore)]
	public OrderCreatePercentageDiscountCodeAttributesInput? ItemPercentageDiscountCode { get; set; }
}
