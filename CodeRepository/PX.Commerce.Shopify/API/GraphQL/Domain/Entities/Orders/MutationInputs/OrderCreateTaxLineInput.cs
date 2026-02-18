#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a tax line input for a line item, showing applied taxes.
/// </summary>
public class OrderCreateTaxLineInput
{
	/// <summary>
	/// Whether the channel that submitted the tax line is liable for remitting.
	/// A value of null indicates unknown liability for the tax line.
	/// </summary>
	[JsonProperty("channelLiable", NullValueHandling = NullValueHandling.Ignore)]
	public bool ChannelLiable { get; set; } = false;

	/// <summary>
	/// The name of the tax line to create.
	/// </summary>
	[JsonProperty("title", Required = Required.Always)]
	public string? Title { get; set; }

	/// <summary>
	/// The amount of tax to be charged on the item.
	/// </summary>
	[JsonProperty("priceSet", NullValueHandling = NullValueHandling.Ignore)]
	public MoneyBagInput? PriceSet { get; set; }

	/// <summary>
	/// The proportion of the item price that the tax represents as a decimal.
	/// </summary>
	[JsonProperty("rate", Required = Required.Always)]
	public decimal? Rate { get; set; }
}

