#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single fulfillment response from Shopify.
/// </summary>
public class FulfillmentGQLResponse : IEntityResponse<FulfillmentGQL>
{
	/// <inheritdoc />
	[JsonProperty("fulfillment")]
	public FulfillmentGQL? TEntityData { get; set; }
}
