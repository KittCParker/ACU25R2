#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains details for a transportation carrier appointment.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CarrierAppointment : BCAPIEntity
{
	/// <summary>
	/// The end timestamp of the appointment in UTC.
	/// </summary>
	[JsonProperty("endTime")]
	public string? EndTime { get; set; }

	/// <summary>
	/// The start timestamp of the appointment in UTC.
	/// </summary>
	[JsonProperty("startTime")]
	public string? StartTime { get; set; }
}
