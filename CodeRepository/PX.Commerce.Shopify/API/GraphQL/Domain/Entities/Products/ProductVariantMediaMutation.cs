#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product variant media mutations for Shopify.
/// </summary>
public class ProductVariantMediaMutation
{
	/// <summary>
	/// Gets or sets the payload for the "productVariantAppendMedia" mutation.
	/// </summary>
	[JsonProperty("productVariantAppendMedia")]
	public ProductVariantAppendMediaPayload? ProductVariantAppendMediaPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productVariantDetachMedia" mutation.
	/// </summary>
	[JsonProperty("productVariantDetachMedia")]
	public ProductVariantDetachMediaPayload? ProductVariantDetachMediaPayload { get; set; }
}
