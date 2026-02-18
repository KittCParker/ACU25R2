#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Specifies the 'ship from' address for the shipment.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ShipmentSource : BCAPIEntity
{
	/// <summary>
	/// Specific details to identify a place.
	/// </summary>
	[CommerceDescription(BCAPICaptions.Address, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[JsonProperty("address")]
	public Address? Address { get; set; }

	/// <summary>
	/// The type of source for this shipment.
	/// </summary>
	/// <value> Can be: SELLER_FACILITY</value>
	[JsonProperty("sourceType")]
	[CommerceDescription(AmazonCaptions.Source, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? SourceType { get; set; }
}
