#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Tracking information for Less-Than-Truckload (LTL) and Small Parcel Delivery (SPD) shipments.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class TrackingDetails : BCAPIEntity
{
	/// <summary>
	/// Contains information related to Less-Than-Truckload (LTL) shipment tracking.
	/// </summary>
	[JsonProperty("ltlTrackingDetail")]
	public LtlTrackingDetail? LtlTrackingDetail { get; set; }

	/// <summary>
	/// TContains information related to Small Parcel Delivery (SPD) shipment tracking.
	/// </summary>
	[JsonProperty("spdTrackingDetail")]
	public SpdTrackingDetail? SpdTrackingDetail { get; set; }
}
