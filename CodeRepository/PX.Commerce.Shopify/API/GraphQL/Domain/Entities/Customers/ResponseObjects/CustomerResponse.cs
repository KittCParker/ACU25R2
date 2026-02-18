#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single customer response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CustomerResponse : IEntityResponse<CustomerDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("customer")]
	public CustomerDataGQL? TEntityData { get; set; }
}
