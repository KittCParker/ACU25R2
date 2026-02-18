#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for inventory level.
/// </summary>
public class InventoryLevelInput
{
	/// <summary>
	/// Gets or sets the available quantity of an inventory item at a location.
	/// </summary>
	/// <value>The available quantity of an inventory item at a location.</value>
	[JsonProperty("availableQuantity", Required = Required.Always)]
	public int AvailableQuantity { get; set; }

	/// <summary>
	/// Gets or sets the ID of a location associated with the inventory level.
	/// </summary>
	/// <value>The ID of a location associated with the inventory level.</value>
	[JsonProperty("locationId", Required = Required.Always)]
	public string? LocationId { get; set; }
}
