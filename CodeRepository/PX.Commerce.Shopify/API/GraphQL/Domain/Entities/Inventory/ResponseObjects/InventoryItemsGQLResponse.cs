#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of inventory items response from Shopify.
/// </summary>
public class InventoryItemsGQLResponse : IEntitiesResponses<InventoryItemGQL, InventoryItemsGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("inventoryItems")]
	public InventoryItemsGQLResponseData? TEntitiesData { get; set; }
}
