#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for inventory quantity.
/// </summary>
public class InventoryQuantityInput
{
	/// <summary>
	/// Gets or sets the current quantity to be compared against the persisted quantity.
	/// </summary>
	/// <value>The current quantity to be compared against the persisted quantity.</value>
	[JsonProperty("compareQuantity", NullValueHandling = NullValueHandling.Ignore)]
	public int? CompareQuantity { get; set; }

	/// <summary>
	/// Gets or sets the inventory item id to which the quantity will be set.
	/// </summary>
	/// <value>The inventory item id.</value>
	[JsonProperty("inventoryItemId", Required = Required.Always)]
	public string? InventoryItemId { get; set; }

	/// <summary>
	/// Gets or sets the location id at which the quantity will be set.
	/// </summary>
	/// <value>The location id.</value>
	[JsonProperty("locationId", Required = Required.Always)]
	public string? LocationId { get; set; }

	/// <summary>
	/// Gets or sets the quantity to which the inventory quantity will be set.
	/// </summary>
	/// <value>The quantity to which the inventory quantity will be set.</value>
	[JsonProperty("quantity", Required = Required.Always)]
	public int? Quantity { get; set; }
}
