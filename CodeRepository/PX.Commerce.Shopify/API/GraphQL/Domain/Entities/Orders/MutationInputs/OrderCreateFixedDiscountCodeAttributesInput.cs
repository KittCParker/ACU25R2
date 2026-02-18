#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A fixed amount discount code applied to the line items on the order.
/// </summary>
public class OrderCreateFixedDiscountCodeAttributesInput : BaseDiscountCodeInput
{
	/// <summary>
	/// The amount that's deducted from the order total. When you create an order, this value is the monetary amount to deduct.
	/// </summary>
	[JsonProperty("amountSet", NullValueHandling = NullValueHandling.Ignore)]
	public MoneyBagInput? AmountSet { get; set; }
}
