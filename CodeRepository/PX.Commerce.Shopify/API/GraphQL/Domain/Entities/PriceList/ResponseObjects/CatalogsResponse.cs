#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of catalog response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CatalogsResponse : IEntitiesResponses<CompanyLocationCatalogGQL, CatalogsResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("catalogs")]
	public CatalogsResponseData? TEntitiesData { get; set; }
}
