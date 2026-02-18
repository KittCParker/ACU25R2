#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product mutations for Shopify.
/// </summary>
public class ProductMutation
{
	/// <summary>
	/// Gets or sets the payload for the "productCreate" mutation.
	/// </summary>
	[JsonProperty("productCreate")]
	public ProductCreatePayload? ProductCreatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productUpdate" mutation.
	/// </summary>
	[JsonProperty("productUpdate")]
	public ProductUpdatePayload? ProductUpdatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productDelete" mutation.
	/// </summary>
	[JsonProperty("productDelete")]
	public ProductDeletePayload? ProductDeletePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productSet" mutation.
	/// </summary>
	[JsonProperty("productSet")]
	public ProductSetPayload? ProductSetPayload { get; set; }
}
