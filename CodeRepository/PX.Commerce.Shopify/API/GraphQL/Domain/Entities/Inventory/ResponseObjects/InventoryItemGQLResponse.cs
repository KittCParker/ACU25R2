#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the inventory item response from Shopify.
/// </summary>
public class InventoryItemGQLResponse : IEntityResponse<InventoryItemGQL>
{
	/// <inheritdoc />
	[JsonProperty("inventoryItem")]
	public InventoryItemGQL? TEntityData { get; set; }
}
