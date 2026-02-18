#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents grouped data for shipment synchronization.
/// </summary>
[CommerceDescription(ShopifyCaptions.ShipmentData, FieldFilterStatus.Filterable, FieldMappingStatus.Skipped)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ShipmentDataGQL : BCAPIEntity
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ShipmentDataGQL"/>.
	/// </summary>
	public ShipmentDataGQL()
	{
		FulfillmentGQLDataList = [];
		ExternShipmentsToRemove = [];
	}

	/// <summary>
	/// Gets or sets the collection of external fulfillments.
	/// </summary>
	[CommerceDescription(ShopifyCaptions.Fulfillment, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	[JsonIgnore]
	public List<FulfillmentGQL> FulfillmentGQLDataList { get; set; }

	/// <summary>
	/// Gets or sets the existing extern shipments need to remove before creating new shipment.
	/// </summary>
	/// <remarks>
	/// The key represents the fulfillment ID to be deleted. While its value contains the respective order ID.
	/// </remarks>
	[JsonIgnore]
	public Dictionary<string, string> ExternShipmentsToRemove { get; set; }
}
