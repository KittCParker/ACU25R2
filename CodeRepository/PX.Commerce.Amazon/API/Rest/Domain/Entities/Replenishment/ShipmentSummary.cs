#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Summary information about a shipment.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ShipmentSummary : BCAPIEntity
{
	/// <summary>
	/// Identifier of a shipment.
	/// </summary>
	/// <value>Identifier of a shipment.</value>
	[JsonProperty("shipmentId")]
	public string? ShipmentId { get; set; }

	/// <summary>
	/// The status of a shipment
	/// </summary>
	/// <value>ABANDONED, CANCELLED, CHECKED_IN, CLOSED, DELETED, DELIVERED, IN_TRANSIT, MIXED, READY_TO_SHIP, RECEIVING,
	/// SHIPPED, UNCONFIRMED, or WORKING.</value>
	[JsonProperty("Status")]
	public string? Status { get; set; }
}
