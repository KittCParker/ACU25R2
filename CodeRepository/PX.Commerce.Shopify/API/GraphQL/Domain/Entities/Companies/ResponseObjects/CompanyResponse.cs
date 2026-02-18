#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single company response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyResponse : IEntityResponse<CompanyDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("company")]
	public CompanyDataGQL? TEntityData { get; set; }
}
