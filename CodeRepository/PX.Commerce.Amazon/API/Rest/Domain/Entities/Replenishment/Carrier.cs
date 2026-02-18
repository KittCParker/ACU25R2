#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The carrier for the inbound shipment.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class Carrier : BCAPIEntity
{
	/// <summary>
	/// The carrier code.
	/// </summary>
	/// <value>For example, USPS or DHLEX.</value>
	[JsonProperty("alphaCode")]
	[CommerceDescription(AmazonCaptions.AlphaCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? AlphaCode { get; set; }

	/// <summary>
	/// The name of the carrier.
	/// </summary>
	[JsonProperty("name")]
	[CommerceDescription(AmazonCaptions.Name, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? Name { get; set; }
}
