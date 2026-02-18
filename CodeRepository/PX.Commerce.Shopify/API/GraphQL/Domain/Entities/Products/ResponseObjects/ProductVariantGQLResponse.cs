#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the product variant response from Shopify.
/// </summary>
public class ProductVariantGQLResponse : IEntityResponse<ProductVariantGQL>
{
	/// <inheritdoc />
	[JsonProperty("productVariant")]
	public ProductVariantGQL? TEntityData { get; set; }
}
