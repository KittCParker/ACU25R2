#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of fulfillment orders response from Shopify.
/// </summary>
public class FulfillmentOrdersGQLResponse : IEntitiesResponses<FulfillmentOrderGQL, FulfillmentOrdersGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("fulfillmentOrders")]
	public FulfillmentOrdersGQLResponseData? TEntitiesData { get; set; }
}
