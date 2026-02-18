#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option value creation/update.
/// </summary>
public class OptionValueSetInput
{
	/// <summary>
	/// Gets or sets the product option value.
	/// </summary>
	/// <value>The product option value.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the value associated with an option.
	/// </summary>
	/// <value>The value associated with an option.</value>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string? Name { get; set; }
}
