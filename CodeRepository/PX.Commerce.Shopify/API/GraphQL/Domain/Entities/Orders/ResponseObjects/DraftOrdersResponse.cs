#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of draft order response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DraftOrdersResponse : IEntitiesResponses<DraftOrderDataGQL, DraftOrdersResponseData>
{
	/// <inheritdoc/>
	[JsonProperty("draftOrders")]
	public DraftOrdersResponseData? TEntitiesData { get; set; }
}
