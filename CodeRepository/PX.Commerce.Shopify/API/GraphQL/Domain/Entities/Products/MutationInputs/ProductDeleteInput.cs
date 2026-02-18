#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for specifying the product to delete.
/// </summary>
public class ProductDeleteInput
{
	/// <summary>
	/// Gets or sets the ID of the product.
	/// </summary>
	/// <value>The ID of the product.</value>
	[JsonProperty("id", Required = Required.Always)]
	public string? Id { get; set; }
}
