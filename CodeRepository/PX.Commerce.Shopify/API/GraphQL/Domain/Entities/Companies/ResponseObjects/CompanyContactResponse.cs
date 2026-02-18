#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single company contact response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyContactResponse : IEntityResponse<CompanyContactDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("companyContact")]
	public CompanyContactDataGQL? TEntityData { get; set; }
}
