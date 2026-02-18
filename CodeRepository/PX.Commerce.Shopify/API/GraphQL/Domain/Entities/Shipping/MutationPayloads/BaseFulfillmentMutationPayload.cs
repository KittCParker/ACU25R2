#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the result of a Fulfillment mutation returned from Shopify's GraphQL API.
/// </summary>
public abstract class BaseFulfillmentMutationPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the returned Fulfillment from operation.
	/// </summary>
	[JsonProperty("fulfillment")]
	[GraphQLField("fulfillment", GraphQLConstants.DataType.Object, typeof(FulfillmentGQL))]
	public FulfillmentGQL? Fulfillment { get; set; }
}
