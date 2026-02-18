#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Summary information about a packing option.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PackingOptionSummary : BCAPIEntity
{
	/// <summary>
	/// Identifier of a packing option.
	/// </summary>
	/// <value>Identifier of a packing option.</value>
	[JsonProperty("packingOptionId")]
	public string? PackingOptionId { get; set; }

	/// <summary>
	/// The status of a shipment
	/// </summary>
	/// <value>OFFERED or ACCEPTED or EXPIRED</value>
	[JsonProperty("Status")]
	public string? Status { get; set; }
}
