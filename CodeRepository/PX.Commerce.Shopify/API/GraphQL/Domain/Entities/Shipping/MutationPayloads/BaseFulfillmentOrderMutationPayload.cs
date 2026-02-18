#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the result of a Fulfillment Order mutation returned from Shopify's GraphQL API.
/// </summary>
public abstract class BaseFulfillmentOrderMutationPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the returned Fulfillment Order from operation.
	/// </summary>
	[JsonProperty("fulfillmentOrder")]
	[GraphQLField("fulfillmentOrder", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderGQL))]
	public FulfillmentOrderGQL? FulfillmentOrder { get; set; }
}
