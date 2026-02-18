#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a fulfillment. In Shopify, a fulfillment represents a shipment of one or more items in an order.
/// When an order has been completely fulfilled, it means that all the items that are included in the order have been sent to the customer. There can be more than one fulfillment for an order.
/// </summary>
[GraphQLObject(NodeName = "fulfillment", ConnectionName = "fulfillments")]
[CommerceDescription(ShopifyCaptions.Fulfillment, FieldFilterStatus.Filterable, FieldMappingStatus.Export)]
public class FulfillmentGQL : BCAPIEntity, INode
{
	#region Constructors

	/// <inheritdoc cref="FulfillmentGQL(string?, Guid?, string?, string?, bool?, string?, string?)"/>
	public FulfillmentGQL() { }

	/// <inheritdoc cref="FulfillmentGQL(string?, Guid?, string?, string?, bool?, string?, string?)"/>
	public FulfillmentGQL(string? orderExternId, Guid? orderLocalId, string? locationExternId, string? entityType, bool? notifyCustomer)
	{
		EntityType = entityType;
		FulfillmentLineItems = new() { Nodes = [] };
		Location = new()
		{
			Id = locationExternId,
		};
		NotifyCustomer = notifyCustomer;
		Order = new()
		{
			Id = orderExternId,
			LocalID = orderLocalId,
		};
	}

	/// <summary>
	/// Initializes a new <see cref="FulfillmentGQL"/> instance.
	/// </summary>
	/// <param name="orderExternId">External order Id of the fulfillment.</param>
	/// <param name="orderLocalId">Local order Id of the fulfillment.</param>
	/// <param name="locationExternId">External location id of the fulfillment.</param>
	/// <param name="entityType">Local shipment type.</param>
	/// <param name="trackingNumber">Tracking number to be used.</param>
	/// <param name="trackingCompany">Company carrier to be used.</param>
	/// <param name="notifyCustomer">Whether the customer should be notified.</param>
	public FulfillmentGQL(string? orderExternId, Guid? orderLocalId, string? locationExternId, string? entityType, bool? notifyCustomer, string? trackingNumber, string? trackingCompany)
		: this(orderExternId, orderLocalId, locationExternId, entityType, notifyCustomer)
	{
		TrackingInfo = new List<FulfillmentTrackingInfoGQL>()
		{
			new FulfillmentTrackingInfoGQL()
			{
				Number = trackingNumber,
				Company = trackingCompany,
			}
		};
	}
	#endregion

	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the Date and time when the fulfillment was created.
	/// </summary>
	[JsonProperty("createdAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? DateCreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the ID of the corresponding resource in the REST Admin API.
	/// </summary>
	[JsonProperty("legacyResourceId")]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.UnsignedInt64)]
	public ulong? LegacyResourceId { get; set; }

	/// <summary>
	/// Gets or sets The location that the fulfillment was processed at.
	/// </summary>
	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(Node))]
	public Node? Location { get; set; }

	/// <summary>
	/// Gets or sets the Human readable reference identifier for this fulfillment.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or set whether the customer should be notified. If set to true, then an email will be sent when the fulfillment is created or updated.
	/// For orders that were initially created using the API, the default value is false. For all other orders, the default value is true.
	/// </summary>
	[ShouldNotSerialize]
	[CommerceDescription(ShopifyCaptions.NotifyCustomer, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public bool? NotifyCustomer { get; set; }

	/// <summary>
	/// Gets or sets the order for which the fulfillment was created.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(Node))]
	public Node? Order { get; set; }

	/// <summary>
	/// Gets or sets the address at which the fulfillment occurred.
	/// This field is intended for tax purposes, as a full address is required for tax providers to accurately calculate taxes.
	/// Typically this is the address of the warehouse or fulfillment center.
	/// </summary>
	[JsonProperty("originAddress")]
	[GraphQLField("originAddress", GraphQLConstants.DataType.Object, typeof(FulfillmentOriginAddressGQL))]
	public FulfillmentOriginAddressGQL? OriginAddress { get; set; }

	/// <summary>
	/// Gets or sets the fulfillment Order Id that current fulfillment belongs to.
	/// </summary>
	[JsonIgnore]
	public string? ParentFulfillmentOrderId { get; set; }

	/// <summary>
	/// Gets or sets the Fulfillment service associated with the fulfillment.
	/// </summary>
	[JsonProperty("service")]
	[GraphQLField("service", GraphQLConstants.DataType.Object, typeof(FulfillmentServiceGQL))]
	[CommerceDescription(ShopifyCaptions.Service, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public FulfillmentServiceGQL? Service { get; set; }

	/// <summary>
	/// Gets or set the flag to indicate the operation to perform in exporting shipment to Shopify.
	/// </summary>
	[JsonIgnore]
	public ShipmentExportOperationToPerform ExportOperationToPerform { get; set; }

	/// <summary>
	/// Gets or sets the ERP's Shipment Type.
	/// </summary>
	/// <example><see cref="BCEntitiesAttribute.ShipmentLine"/></example>
	[JsonIgnore]
	public virtual string? EntityType { get; set; }

	/// <summary>
	/// Gets or sets the status of the fulfillment.
	/// </summary>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Status { get; set; }

	/// <summary>
	/// Gets or sets the tracking information associated with the fulfillment, such as the tracking company, tracking number, and tracking URL.
	/// </summary>
	[JsonProperty("trackingInfo")]
	[GraphQLField("trackingInfo", GraphQLConstants.DataType.Object, typeof(FulfillmentTrackingInfoGQL))]
	[CommerceDescription(ShopifyCaptions.TrackingInfo, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public IEnumerable<FulfillmentTrackingInfoGQL>? TrackingInfo { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the fulfillment was last updated.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	#region Connections
	/// <summary>
	/// Gets or sets the list of the fulfillment's line items.
	/// </summary>
	[JsonProperty("fulfillmentLineItems", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("fulfillmentLineItems", GraphQLConstants.DataType.Connection, typeof(FulfillmentLineItemGQL))]
	public Connection<FulfillmentLineItemGQL>? FulfillmentLineItems { get; set; }

	/// <summary>
	/// Proxy property for getting <see cref="FulfillmentLineItems"/> nodes.
	/// </summary>
	[JsonIgnore]
	public List<FulfillmentLineItemGQL>? FulfillmentLineItemsList {
		get => FulfillmentLineItems?.Nodes;
		set => FulfillmentLineItems = new() { Nodes = value };
	}
	#endregion
}
