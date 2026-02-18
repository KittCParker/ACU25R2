#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single fulfillment order response from Shopify.
/// </summary>
public class FulfillmentOrderGQLResponse : IEntityResponse<FulfillmentOrderGQL>
{
	/// <inheritdoc />
	[JsonProperty("fulfillmentOrder")]
	public FulfillmentOrderGQL? TEntityData { get; set; }
}
