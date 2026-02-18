#nullable enable

using System.ComponentModel;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Filter for  InboundTransportationOption
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class FilterInboundTransportationOption : Filter
{
	/// <summary>
	/// The placement option to get transportation
	/// </summary>
	[Description("placementOptionId")]
	public string? PlacementOptionId { get; set; }

	/// <summary>
	/// The shipment to get transportation options
	/// </summary>
	[Description("shipmentId")]
	public string? ShipmentId { get; set; }
}
