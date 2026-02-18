#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains a start and end DateTime representing a time range.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class Window: BCAPIEntity
{
	/// <summary>
	/// The end timestamp of the window.
	/// </summary>
	[JsonProperty("end")]
	public string? End { get; set; }

	/// <summary>
	/// The start timestamp of the window
	/// </summary>
	[JsonProperty("start")]
	public string? Start { get; set; }

	/// <summary>
	/// The timestamp at which this Window can no longer be edited.
	/// </summary>
	[JsonProperty("editableUntil")]
	public string? EditableUntil { get; set; }
}
