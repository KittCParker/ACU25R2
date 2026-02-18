#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product variant bulk mutations for Shopify.
/// </summary>
public class ProductVariantsBulkMutation
{
	/// <summary>
	/// Gets or sets the payload for the "productVariantsBulkCreate" mutation.
	/// </summary>
	[JsonProperty("productVariantsBulkCreate")]
	public ProductVariantsBulkCreatePayload? ProductVariantsBulkCreatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productVariantsBulkUpdate" mutation.
	/// </summary>
	[JsonProperty("productVariantsBulkUpdate")]
	public ProductVariantsBulkUpdatePayload? ProductVariantsBulkUpdatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productVariantsBulkDelete" mutation.
	/// </summary>
	[JsonProperty("productVariantsBulkDelete")]
	public ProductVariantsBulkDeletePayload? ProductVariantsBulkDeletePayload { get; set; }
}
