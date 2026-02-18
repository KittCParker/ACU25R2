#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Summary information about a placement option.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PlacementOptionSummary : BCAPIEntity
{
	/// <summary>
	/// Identifier of a placement option.
	/// </summary>
	/// <value>Identifier of a placement option.</value>
	[JsonProperty("placementOptionId")]
	public string? PlacementOptionId { get; set; }

	/// <summary>
	/// The status of a shipment
	/// </summary>
	/// <value>OFFERED or ACCEPTED</value>
	[JsonProperty("Status")]
	public string? Status { get; set; }
}
