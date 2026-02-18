#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Dates for ship window
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class Dates: BCAPIEntity
{
	/// <summary>
	/// Contains a start and end DateTime representing a time range.
	/// </summary>
	[JsonProperty("readyToShipWindow")]
	public Window? ReadyToShipWindow { get; set; }
}
