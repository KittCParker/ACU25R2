#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Selected delivery window attributes.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class SelectedDeliveryWindow : BCAPIEntity
{
	/// <summary>
	/// Identifies type of Delivery Window Availability. Values: AVAILABLE, CONGESTED
	/// </summary>
	[JsonProperty("availabilityType")]
	public string? AvailabilityType { get; set; }

	/// <summary>
	/// Identifier of a delivery window option. A delivery window option represent one option for when a shipment is expected to be delivered.
	/// </summary>
	[JsonProperty("deliveryWindowOptionId")]
	public string? DeliveryWindowOptionId { get; set; }

	/// <summary>
	/// The timestamp at which this Window can no longer be edited.
	/// </summary>
	[JsonProperty("editableUntil")]
	public string? EditableUntil { get; set; }

	/// <summary>
	/// The end timestamp of the window.
	/// </summary>
	[JsonProperty("endDate")]
	public string? EndDate { get; set; }

	/// <summary>
	/// The start timestamp of the window.
	/// </summary>
	[JsonProperty("startDate")]
	public string? StartDate { get; set; }
}
