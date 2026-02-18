#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The Amazon fulfillment center address and warehouse ID.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ShipmentDestination : BCAPIEntity
{
	/// <summary>
	/// The address the shipment should be sent to. Empty if the destination type is AMAZON_OPTIMIZED.
	/// </summary>
	[JsonProperty("address")]
	[CommerceDescription(BCAPICaptions.Address, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public Address? Address { get; set; }

	/// <summary>
	/// The type of destination for this shipment
	/// </summary>
	/// <value>. Can be: AMAZON_OPTIMIZED, AMAZON_WAREHOUSE.</value>
	[JsonProperty("destinationType")]
	[CommerceDescription(AmazonCaptions.DestinationType, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? DestinationType { get; set; }

	/// <summary>
	/// The warehouse that the shipment should be sent to. Empty if the destination type is AMAZON_OPTIMIZED.
	/// </summary>
	[JsonProperty("warehouseId")]
	[CommerceDescription(BCAPICaptions.WarehouseID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? WarehouseId { get; set; }
}
