#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Report Options
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ReportOptions
{
	/// <summary>
	/// Event Type
	/// </summary>
	[JsonProperty("eventType")]
	public string? EventType { get; set; }
}
