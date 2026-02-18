#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single company location response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyLocationResponse : IEntityResponse<CompanyLocationDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("companyLocation")]
	public CompanyLocationDataGQL TEntityData { get; set; }
}
