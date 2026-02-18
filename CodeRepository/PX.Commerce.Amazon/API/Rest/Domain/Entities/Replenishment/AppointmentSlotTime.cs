#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// An appointment slot time with start and end.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class AppointmentSlotTime : BCAPIEntity
{
	/// <summary>
	/// The end timestamp.
	/// </summary>
	[JsonProperty("endDate")]
	public string? EndDate { get; set; }

	/// <summary>
	/// The start timestamp.
	/// </summary>
	[JsonProperty("startDate")]
	public string? StartDate { get; set; }
}
