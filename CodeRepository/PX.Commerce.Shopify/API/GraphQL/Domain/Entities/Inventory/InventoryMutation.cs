#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product inventory mutations for Shopify.
/// </summary>
public class InventoryMutation
{
	/// <summary>
	/// Gets or sets the payload for the "inventorySetQuantities" mutation.
	/// </summary>
	[JsonProperty("inventorySetQuantities")]
	public InventorySetQuantitiesPayload? InventorySetQuantitiesPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "inventoryItemUpdate" mutation.
	/// </summary>
	[JsonProperty("inventoryItemUpdate")]
	public InventoryItemUpdatePayload? InventoryItemUpdatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "inventoryBulkToggleActivation" mutation.
	/// </summary>
	[JsonProperty("inventoryBulkToggleActivation")]
	public InventoryBulkToggleActivationPayload? InventoryBulkToggleActivationPayload { get; set; }
}
