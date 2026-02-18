#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyLocationsResponse : IEntitiesResponses<CompanyLocationDataGQL, CompanyLocationsResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("companyLocations")]
	public CompanyLocationsResponseData? TEntitiesData { get; set; }
}
