#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of orders response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrdersResponse : IEntitiesResponses<OrderDataGQL, OrdersResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("orders")]
	public OrdersResponseData? TEntitiesData { get; set; }
}
