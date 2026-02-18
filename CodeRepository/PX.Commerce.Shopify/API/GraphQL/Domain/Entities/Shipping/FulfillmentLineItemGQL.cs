#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a line item from an order that's included in a fulfillment.
/// </summary>
[GraphQLObject(NodeName = "fulfillmentLineItem", ConnectionName = "fulfillmentLineItems")]
public class FulfillmentLineItemGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the number of line items in the fulfillment.
	/// </summary>
	[JsonProperty("quantity")]
	[GraphQLField("quantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int Quantity { get; set; }

	/// <summary>
	/// The associated order line item.
	/// </summary>
	[JsonProperty("lineItem")]
	[GraphQLField("lineItem", GraphQLConstants.DataType.Object, typeof(BaseOrderLineItemGQL))]
	public BaseOrderLineItemGQL? LineItem { get; set; }
}
