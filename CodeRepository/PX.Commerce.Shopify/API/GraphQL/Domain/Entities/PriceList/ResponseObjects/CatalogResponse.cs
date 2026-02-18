#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single catalog response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CatalogResponse : IEntityResponse<CompanyLocationCatalogGQL>
{
	/// <inheritdoc/>
	[JsonProperty("catalog")]
	public CompanyLocationCatalogGQL? TEntityData { get; set; }
}
