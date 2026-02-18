#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the inventory level response from Shopify.
/// </summary>
public class InventoryLevelGQLResponse : IEntityResponse<InventoryLevelGQL>
{
	/// <inheritdoc />
	[JsonProperty("inventoryLevel")]
	public InventoryLevelGQL? TEntityData { get; set; }
}
