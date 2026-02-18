#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Shopify;
using PX.Commerce.Shopify.API.GraphQL;
using System;

/// <summary>
/// Represents the delivery method used by a fulfillment order.
/// </summary>
[GraphQLObject(NodeName = "deliveryMethod")]
public class DeliveryMethodGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the latest delivery date and time when the fulfillment is expected to arrive at the buyer's location.
	/// </summary>
	[JsonProperty("maxDeliveryDateTime")]
	[GraphQLField("maxDeliveryDateTime", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.MaximumDeliveryDate)]
	public DateTime? MaxDeliveryDateTime { get; set; }

	/// <summary>
	/// Gets or sets the type of the delivery method.
	/// </summary>
	[JsonProperty("methodType")]
	[GraphQLField("methodType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.DeliveryMethod)]
	public string? MethodType { get; set; }

	/// <summary>
	/// Gets or sets the earliest delivery date and time when the fulfillment is expected to arrive at the buyer's location.
	/// </summary>
	[JsonProperty("minDeliveryDateTime")]
	[GraphQLField("minDeliveryDateTime", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.MinimumDeliveryDate)]
	public DateTime? MinDeliveryDateTime { get; set; }
}
