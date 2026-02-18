#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents one of the actions that the fulfillment order supports in its current state.
/// </summary>
public class FulfillmentOrderSupportedActionGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or Sets the action value.
	/// </summary>
	[JsonProperty("action")]
	[GraphQLField("action", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Action { get; set; }
}
