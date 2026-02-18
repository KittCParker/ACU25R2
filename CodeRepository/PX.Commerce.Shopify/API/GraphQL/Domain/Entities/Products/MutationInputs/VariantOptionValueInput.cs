#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for variant option value.
/// </summary>
public class VariantOptionValueInput
{
	/// <summary>
	/// Gets or sets the product option value ID.
	/// </summary>
	/// <value>The product option value ID.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the product option value name.
	/// </summary>
	/// <value>The product option value name.</value>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the product option ID.
	/// </summary>
	/// <value>The product option ID.</value>
	[JsonProperty("optionId", NullValueHandling = NullValueHandling.Ignore)]
	public string? OptionId { get; set; }

	/// <summary>
	/// Gets or sets the product option name.
	/// </summary>
	/// <value>The product option name.</value>
	[JsonProperty("optionName", NullValueHandling = NullValueHandling.Ignore)]
	public string? OptionName { get; set; }
}
