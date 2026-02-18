#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the product response from Shopify.
/// </summary>
public class ProductGQLResponse : IEntityResponse<ProductDataGQL>
{
	/// <inheritdoc />
	[JsonProperty("product")]
	public ProductDataGQL? TEntityData { get; set; }
}
