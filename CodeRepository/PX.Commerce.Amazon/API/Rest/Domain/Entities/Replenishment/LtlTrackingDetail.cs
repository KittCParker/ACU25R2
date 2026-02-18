#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains information related to Less-Than-Truckload (LTL) shipment tracking.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class LtlTrackingDetail : BCAPIEntity
{
	/// <summary>
	/// The number of the carrier shipment acknowledgement document.
	/// </summary>
	/// <value>The number of the carrier shipment acknowledgement document.</value>
	[JsonProperty("billOfLadingNumber")]
	public string? BillOfLadingNumber { get; set; }

	/// <summary>
	///The number associated with the freight bill.
	/// </summary>
	/// <value>The number associated with the freight bill.</value>
	[JsonProperty("freightBillNumber")]
	public List<string>? FreightBillNumber { get; set; }
}
