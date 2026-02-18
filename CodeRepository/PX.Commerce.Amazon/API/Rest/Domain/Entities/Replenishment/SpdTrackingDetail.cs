#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains information related to Small Parcel Delivery (SPD) shipment tracking.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class SpdTrackingDetail : BCAPIEntity
{
	/// <summary>
	/// Contains information related to Small Parcel Delivery (SPD) shipment tracking items
	/// </summary>
	[JsonProperty("spdTrackingItems")]
	public List<SpdTrackingItem>? SpdTrackingItems { get; set; }
}
