#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The FulfillmentOrder resource represents either an item or a group of items in an order that are to be fulfilled from <b>the same location</b>.
/// There can be more than one fulfillment order for an order at a given location.
/// </summary>
[JsonObject(Description = "fulfillment_order")]
[CommerceDescription(ShopifyCaptions.FulfillmentOrder, FieldFilterStatus.Filterable, FieldMappingStatus.Export)]
[GraphQLObject(NodeName = "fulfillmentOrder", ConnectionName = "fulfillmentOrders")]
public class FulfillmentOrderGQL : BCAPIEntity, INode
{
	/// <summary>
	/// Represents arguments for the fulfillment order query.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents whether to include closed fulfillment orders.
		/// </summary>
		[GraphQLArgument("includeClosed", GraphQLConstants.ScalarType.Boolean)]
		public abstract class IncludeClosed { }

		/// <summary>
		/// ID of the channel that created the order.
		/// </summary>
		[JsonProperty("channelId")]
		[GraphQLField("channelId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string ChannelId { get; set; }

		/// <summary>
		/// Represents sort the fulfillment order list using a key.
		/// </summary>
		[GraphQLArgument("sortKey", nameof(FulfillmentOrderSortKeys))]
		public abstract class SortKey { }
	}

	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the ID of the location that has been assigned to do the work.
	/// </summary>
	[JsonProperty("assignedLocation")]
	[GraphQLField("assignedLocation", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderAssignedLocationGQL))]
	public FulfillmentOrderAssignedLocationGQL? AssignedLocation { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the fulfillment order was created.
	/// </summary>
	[JsonProperty("createdAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the delivery method of this fulfillment order.
	/// </summary>
	[JsonProperty("deliveryMethod")]
	[GraphQLField("deliveryMethod", GraphQLConstants.DataType.Object, typeof(DeliveryMethodGQL))]
	public DeliveryMethodGQL? DeliveryMethod { get; set; }

	/// <summary>
	/// ID of the channel that created the order.
	/// </summary>
	[JsonProperty("channelId")]
	[GraphQLField("channelId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? ChannelId { get; set; }

	/// <summary>
	/// Gets or sets the destination where the items should be sent.
	/// </summary>
	[JsonProperty("destination")]
	[GraphQLField("destination", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderDestinationGQL))]
	public FulfillmentOrderDestinationGQL? Destination { get; set; }

	/// <summary>
	/// Gets or sets the date and time at which the fulfillment order will be fulfillable. When this date and time is reached, the scheduled fulfillment order is automatically transitioned to open.
	/// For example, the fulfill_at date for a subscription order might be the 1st of each month, a pre-order fulfill_at date would be nil, and a standard order fulfill_at date would be the order creation date.
	/// </summary>
	[JsonProperty("fulfillAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("fulfillAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? FulfillAt { get; set; }

	/// <summary>
	/// Gets or sets the latest date and time by which all items in the fulfillment order need to be fulfilled.
	/// </summary>
	[JsonProperty("fulfillBy", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("fulfillBy", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? FulfillBy { get; set; }

	/// <summary>
	/// Gets or sets the reason for the fulfillment hold.
	/// </summary>
	/// <example><see cref="FulfillmentHoldReason.AwaitingPayment"/></example>
	[JsonIgnore]
	public string? FulfillmentHoldReason { get; set; }

	/// <summary>
	/// Gets or sets the ID of order that's associated with the fulfillment order.
	/// </summary>
	[JsonProperty("orderId")]
	[GraphQLField("orderId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? OrderId { get; set; }

	/// <summary>
	/// Gets or sets the current request status of the fulfillment order.
	/// </summary>
	[JsonProperty("requestStatus")]
	[GraphQLField("requestStatus", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? RequestStatus { get; set; }

	/// <summary>
	/// Gets or sets the status of the fulfillment order.
	/// </summary>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Status { get; set; }

	/// <summary>
	/// Gets or sets the actions that can be performed on this fulfillment order.
	/// </summary>
	[JsonProperty("supportedActions")]
	[GraphQLField("supportedActions", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderSupportedActionGQL))]
	public IEnumerable<FulfillmentOrderSupportedActionGQL>? SupportedActions { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the fulfillment order was last updated.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	#region Connections
	/// <summary>
	/// Gets or sets the list of the fulfillment order's line items.
	/// </summary>
	[JsonProperty("lineItems", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("lineItems", GraphQLConstants.DataType.Connection, typeof(FulfillmentOrderLineItemGQL))]
	public Connection<FulfillmentOrderLineItemGQL>? FulfillmentOrderLineItems { get; set; }

	/// <summary>
	/// Proxy property for getting <see cref="FulfillmentOrderLineItems"/> nodes.
	/// </summary>
	[JsonIgnore]
	public List<FulfillmentOrderLineItemGQL>? FulfillmentOrderLineItemsList { get => FulfillmentOrderLineItems?.Nodes; }

	/// <summary>
	/// Gets or sets the list of fulfillments for the fulfillment order.
	/// </summary>
	[JsonProperty("fulfillments", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("fulfillments", GraphQLConstants.DataType.Connection, typeof(FulfillmentGQL))]
	public Connection<FulfillmentGQL>? Fulfillments { get; set; }

	/// <summary>
	/// Proxy property for getting <see cref="Fulfillments"/> nodes.
	/// </summary>
	[JsonIgnore]
	public List<FulfillmentGQL>? FulfillmentsList { get => Fulfillments?.Nodes; }
	#endregion
}
