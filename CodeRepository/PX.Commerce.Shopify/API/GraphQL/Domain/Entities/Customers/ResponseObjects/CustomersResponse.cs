#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of customers orders response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CustomersResponse : IEntitiesResponses<CustomerDataGQL, CustomersResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("customers")]
	public CustomersResponseData? TEntitiesData { get; set; }
}
