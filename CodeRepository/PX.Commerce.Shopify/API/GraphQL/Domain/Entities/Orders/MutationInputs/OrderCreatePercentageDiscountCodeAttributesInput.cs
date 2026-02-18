#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A percentage discount code applied to the line items on the order.
/// </summary>
public class OrderCreatePercentageDiscountCodeAttributesInput : BaseDiscountCodeInput
{
	/// <summary>
	/// The amount that's deducted from the order total. When you create an order, this value is the percentage to deduct.
	/// </summary>
	[JsonProperty("percentage", NullValueHandling = NullValueHandling.Ignore)]
	public decimal? Percentage { get; set; }
}
