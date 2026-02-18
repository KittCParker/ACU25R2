#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains information pertaining to a transportation option and the related carrier.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class TransportationOption : BCAPIEntity
{
	/// <summary>
	/// The carrier for the inbound shipment.
	/// </summary>
	[JsonProperty("carrier")]
	[CommerceDescription(AmazonCaptions.Carrier, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public Carrier? Carrier { get; set; }

	/// <summary>
	/// Contains details for a transportation carrier appointment.
	/// This appointment is vended out by Amazon and is an indicator for when a transportation carrier is accepting shipments to be picked up.
	/// </summary>
	[JsonProperty("carrierAppointment")]
	public CarrierAppointment? CarrierAppointment { get; set; }

	/// <summary>
	/// Identifies a list of preconditions for confirming the transportation option.
	/// </summary>
	[JsonProperty("preconditions")]
	public List<string>? Preconditions { get; set; }

	/// <summary>
	/// The estimated shipping cost associated with the transportation option.
	/// </summary>
	[JsonProperty("quote")]
	public Quote? Quote { get; set; }

	/// <summary>
	/// Identifier of a shipment. A shipment contains the boxes and units being inbounded.
	/// </summary>
	[JsonProperty("shipmentId")]
	[CommerceDescription(AmazonCaptions.ShipmentID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? ShipmentId { get; set; }

	/// <summary>
	/// Mode of shipment transportation that this option will provide.
	/// </summary>
	[JsonProperty("shippingMode")]
	[CommerceDescription(AmazonCaptions.ShippingMode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? ShippingMode { get; set; }

	/// <summary>
	/// Shipping program for the option.
	/// </summary>
	[JsonProperty("shippingSolution")]
	[CommerceDescription(AmazonCaptions.ShippingSolution, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? ShippingSolution { get; set; }

	/// <summary>
	/// Identifier of a transportation option.
	/// </summary>
	[JsonProperty("transportationOptionId")]
	public string? TransportationOptionId { get; set; }
}
