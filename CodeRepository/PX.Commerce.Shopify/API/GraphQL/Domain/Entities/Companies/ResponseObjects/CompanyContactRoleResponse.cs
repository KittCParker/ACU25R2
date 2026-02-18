#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single company contact role response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyContactRoleResponse : IEntityResponse<CompanyContactRoleDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("companyContactRole")]
	public CompanyContactRoleDataGQL TEntityData { get; set; }
}
