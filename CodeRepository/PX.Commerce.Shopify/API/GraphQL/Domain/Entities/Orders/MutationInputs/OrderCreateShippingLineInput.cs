#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields for a shipping line to create for an order.
/// </summary>
public class OrderCreateShippingLineInput
{
	/// <summary>
	/// A reference to the shipping method.
	/// </summary>
	[JsonProperty("code", NullValueHandling = NullValueHandling.Ignore)]
	public string? Code { get; set; }

	/// <summary>
	/// The title of the shipping method.
	/// </summary>
	[JsonProperty("title", Required = Required.Always)]
	public string? Title { get; set; }

	/// <summary>
	/// The price of this shipping method in the shop currency. Can't be negative.
	/// </summary>
	[JsonProperty("priceSet", Required = Required.Always)]
	public MoneyBagInput? PriceSet { get; set; }

	/// <summary>
	/// The source of the shipping method.
	/// </summary>
	[JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
	public string? Source { get; set; }
}

