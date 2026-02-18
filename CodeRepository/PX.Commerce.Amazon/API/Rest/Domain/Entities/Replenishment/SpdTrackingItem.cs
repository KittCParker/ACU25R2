#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains information used to track and identify a Small Parcel Delivery (SPD) item.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class SpdTrackingItem: BCAPIEntity
{
	/// <summary>
	/// The ID provided by Amazon that identifies a given box.
	/// </summary>
	/// <value>This ID is comprised of the external shipment ID (which is generated after transportation has been confirmed) and the index of the box.</value>
	[JsonProperty("boxId")]
	public string? BoxId { get; set; }

	/// <summary>
	/// The tracking ID associated with each box in a non-Amazon partnered Small Parcel Delivery (SPD) shipment.
	/// </summary>
	/// <value>The tracking ID associated with each box in a non-Amazon partnered Small Parcel Delivery (SPD) shipment.</value>
	[JsonProperty("trackingId")]
	public string? TrackingId { get; set; }

	/// <summary>
	/// Whether or not Amazon has validated the tracking number. If more than 24 hours have passed and the status is not yet 'VALIDATED', please verify the number and update if necessary. 
	/// </summary>
	/// <value>VALIDATED, NOT_VALIDATED.</value>
	[JsonProperty("trackingNumberValidationStatus")]
	public string? TrackingNumberValidationStatus { get; set; }
}
