#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of products response from Shopify.
/// </summary>
public class ProductsGQLResponse : IEntitiesResponses<ProductDataGQL, ProductsGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("products")]
	public ProductsGQLResponseData? TEntitiesData { get; set; }
}

