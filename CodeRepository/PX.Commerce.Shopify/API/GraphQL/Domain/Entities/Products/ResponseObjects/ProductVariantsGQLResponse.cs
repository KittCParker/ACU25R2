#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of product variants response from Shopify.
/// </summary>
public class ProductVariantsGQLResponse : IEntitiesResponses<ProductVariantGQL, ProductVariantsGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("productVariants")]
	public ProductVariantsGQLResponseData? TEntitiesData { get; set; }
}

