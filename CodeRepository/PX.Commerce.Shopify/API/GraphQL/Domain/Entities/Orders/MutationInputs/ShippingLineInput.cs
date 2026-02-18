using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies the shipping details for the order.
/// </summary>
public class ShippingLineInput
{
	/// <summary>
	/// Price of the shipping rate with currency. If provided, price will be ignored.
	/// </summary>
	[JsonProperty("priceWithCurrency", NullValueHandling = NullValueHandling.Ignore)]
	public MoneyInput PriceWithCurrency { get; set; }

	/// <summary>
	/// A unique identifier for the shipping rate.
	/// </summary>
	[JsonProperty("shippingRateHandle", NullValueHandling = NullValueHandling.Ignore)]
	public string ShippingRateHandle { get; set; }

	/// <summary>
	/// Title of the shipping rate.
	/// </summary>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; set; }
}
