#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of price lists response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PriceListsResponse : IEntitiesResponses<PriceListGQL, PriceListsResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("priceLists")]
	public PriceListsResponseData? TEntitiesData { get; set; }
}
