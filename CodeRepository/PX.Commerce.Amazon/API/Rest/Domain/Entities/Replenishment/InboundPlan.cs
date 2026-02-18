#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Inbound plan containing details of the inbound workflow.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class InboundPlan : BCAPIEntity
{
	/// <summary>
	/// The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.
	/// </summary>
	/// <value>The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.</value>
	[JsonProperty("createdAt")]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// The date when the order was created.
	/// </summary>
	/// <value>The date when the order was created.</value>
	[JsonProperty("inboundPlanId")]
	public string? InboundPlanId { get; set; }

	/// <summary>
	/// The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.
	/// </summary>
	/// <value>The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.</value>
	[JsonProperty("lastUpdatedAt")]
	public DateTime? LastUpdatedAt { get; set; }

	/// <summary>
	/// Human-readable name of the inbound plan.
	/// </summary>
	/// <value>Human-readable name of the inbound plan.</value>
	[JsonProperty("name")]
	public string? Name { get; set; }

	/// <summary>
	/// Packing options for the inbound plan
	/// </summary>
	/// <value>Packing options for the inbound plan.</value>
	[JsonProperty("packingOptions")]
	public List<PackingOptionSummary>? PackingOptions { get; set; }

	/// <summary>
	/// Placement options for the inbound plan.
	/// </summary>
	/// <value>Placement options for the inbound plan.</value>
	[JsonProperty("placementOptions")]
	public List<PlacementOptionSummary>? PlacementOptions { get; set; }

	/// <summary>
	/// Shipment IDs for the inbound plan. Only shipments from the chosen placement option will be returned.
	/// </summary>
	/// <value>Shipment IDs for the inbound plan. Only shipments from the chosen placement option will be returned.</value>
	[JsonProperty("shipments")]
	public List<ShipmentSummary>? Shipments { get; set; }

	/// <summary>
	/// Specific details to identify a place.
	/// </summary>
	/// <value>Specific details to identify a place.</value>
	[JsonProperty("sourceAddress")]
	public Address? SourceAddress { get; set; }

	/// <summary>
	/// Current status of the inbound plan.
	/// </summary>
	/// <value>ACTIVE, VOIDED, SHIPPED, ERRORED.</value>
	[JsonProperty("Status")]
	public string? Status { get; set; }
}
