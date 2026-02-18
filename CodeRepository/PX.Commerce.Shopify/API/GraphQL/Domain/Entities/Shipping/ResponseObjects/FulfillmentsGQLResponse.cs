#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of fulfillments response from Shopify.
/// </summary>
public class FulfillmentsGQLResponse : IEntitiesResponses<FulfillmentGQL, FulfillmentsGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("fulfillments")]
	public FulfillmentsGQLResponseData? TEntitiesData { get; set; }
}
