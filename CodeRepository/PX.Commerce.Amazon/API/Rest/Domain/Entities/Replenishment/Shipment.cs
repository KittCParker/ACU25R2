#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
///  Contains information pertaining to a shipment in an inbound plan.
/// </summary>
[CommerceDescription(AmazonCaptions.Shipment, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class InventoryShipment : BCAPIEntity
{
	/// <summary>
	/// A unique identifier created by Amazon that identifies this Amazon-partnered, Less Than Truckload/Full Truckload (LTL/FTL) shipment.
	/// </summary>
	/// <value>A unique identifier created by Amazon that identifies this Amazon-partnered, Less Than Truckload/Full Truckload (LTL/FTL) shipment.</value>
	[JsonProperty("amazonReferenceId")]
	[CommerceDescription(AmazonCaptions.AmazonReferenceID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? AmazonReferenceId { get; set; }

	/// <summary>
	/// The seller's contact information.
	/// </summary>
	/// <value>The seller's contact information.</value>
	[JsonProperty("contactInformation")]
	public ContactInformation? ContactInformation { get; set; }

	/// <summary>
	/// Specifies the date that the seller expects their shipment will be shipped.
	/// </summary>
	/// <value>Specifies the date that the seller expects their shipment will be shipped.</value>
	[JsonProperty("dates")]
	public Dates? Dates { get; set; }

	/// <summary>
	/// The Amazon fulfillment center address and warehouse ID.
	/// </summary>
	/// <value>The Amazon fulfillment center address and warehouse ID.</value>
	[JsonProperty("destination")]
	[CommerceDescription(AmazonCaptions.Destination, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public ShipmentDestination? Destination { get; set; }

	/// <summary>
	///Freight information describes the skus being transported
	/// </summary>
	/// <value>Freight information describes the skus being transported</value>
	[JsonProperty("freightInformation")]
	public FreightInformation? FreightInformation { get; set; }

	/// <summary>
	/// The name of the shipment.
	/// </summary>
	/// <value>The name of the shipment.</value>
	[CommerceDescription(AmazonCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[JsonProperty("name")]
	public string? Name { get; set; }

	/// <summary>
	/// The identifier of a placement option.
	/// </summary>
	/// <value>The identifier of a placement option.</value>
	[JsonProperty("placementOptionId")]
	public string? PlacementOptionId { get; set; }

	/// <summary>
	/// Selected delivery window attributes
	/// </summary>
	/// <value>Selected delivery window attributes.</value>
	[JsonProperty("selectedDeliveryWindow")]
	public SelectedDeliveryWindow? selectedDeliveryWindow { get; set; }

	/// <summary>
	/// Identifier of a transportation option.
	/// </summary>
	/// <value>Identifier of a transportation option.</value>
	[JsonProperty("selectedTransportationOptionId")]
	public string? SelectedTransportationOptionId { get; set; }

	/// <summary>
	/// List of self ship appointment details.
	/// </summary>
	/// <value>List of self ship appointment details.</value>
	[JsonProperty("selfShipAppointmentDetails")]
	public List<SelfShipAppointmentDetails>? SelfShipAppointmentDetails { get; set; }

	/// <summary>
	/// The confirmed shipment ID which shows up on labels 
	/// </summary>
	/// <value>The confirmed shipment ID which shows up on labels </value>
	[JsonProperty("shipmentConfirmationId")]
	[CommerceDescription(AmazonCaptions.ShipmentConfirmationID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? ShipmentConfirmationId { get; set; }

	/// <summary>
	/// Identifier of a shipment.
	/// </summary>
	/// <value>Identifier of a shipment.</value>
	[CommerceDescription(AmazonCaptions.ShipmentID, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	[JsonProperty("shipmentId")]
	public string? ShipmentId { get; set; }

	/// <summary>
	/// Specifies the 'ship from' address for the shipment.
	/// </summary>
	/// <value>Specifies the 'ship from' address for the shipment.</value>
	//[CommerceDescription(AmazonCaptions.ShipmentData, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	[JsonProperty("source")]
	[CommerceDescription(AmazonCaptions.Source, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public ShipmentSource? Source { get; set; }

	/// <summary>
	/// The status of a shipment.
	/// </summary>
	/// <value>BANDONED, CANCELLED, CHECKED_IN, CLOSED, DELETED, DELIVERED, IN_TRANSIT, MIXED, READY_TO_SHIP, RECEIVING, SHIPPED, UNCONFIRMED, or WORKING</value>
	[CommerceDescription(AmazonCaptions.Status, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	[JsonProperty("status")]
	public string? Status { get; set; }

	/// <summary>
	/// Tracking information for Less-Than-Truckload (LTL) and Small Parcel Delivery (SPD) shipments.
	/// </summary>
	/// <value>Tracking information for Less-Than-Truckload (LTL) and Small Parcel Delivery (SPD) shipments..</value>
	[JsonProperty("trackingDetails")]
	public TrackingDetails? TrackingDetails { get; set; }

	/// <summary>
	/// List of Items in shipment
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.Items, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<ReplenishmentItem>? Items { get; set; }

	/// <summary>
	/// List of transporation options
	/// </summary>
	[CommerceDescription(AmazonCaptions.TransportationOption, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<TransportationOption>? TransportationOptions { get; set; }

	/// <summary>
	/// Inbound plan ID
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(AmazonCaptions.InboundPlan, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? InboundPlanID { get; set; }

	/// <summary>
	/// Inbound plan status
	/// </summary>
	[JsonIgnore]
	public string? InboundPlanStatus { get; set; }

	/// <inheritdoc/>
	public override string CalculateHash() => CalculateHashOptional(nameof(Items));
}
