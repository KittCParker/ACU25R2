#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option value update.
/// </summary>
public class OptionValueUpdateInput : OptionValueCreateInput
{
	/// <summary>
	/// Gets or sets the product option value id.
	/// </summary>
	/// <value>The product option value id.</value>
	[JsonProperty("id", Required = Required.Always)]
	public string? Id { get; set; }
}
