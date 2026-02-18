#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option value creation.
/// </summary>
public class OptionValueCreateInput
{
	/// <summary>
	/// Gets or sets the metafield value associated with an option.
	/// </summary>
	/// <value>The metafield value associated with an option.</value>
	[JsonProperty("linkedMetafieldValue", NullValueHandling = NullValueHandling.Ignore)]
	public string? LinkedMetafieldValue { get; set; }

	/// <summary>
	/// Gets or sets the value associated with an option.
	/// </summary>
	/// <value>The value associated with an option.</value>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string? Name { get; set; }
}
