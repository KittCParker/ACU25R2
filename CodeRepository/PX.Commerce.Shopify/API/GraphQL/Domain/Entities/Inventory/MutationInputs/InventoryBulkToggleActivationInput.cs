#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Modify the activation status of an inventory item at locations.
/// </summary>
public class InventoryBulkToggleActivationInput
{
	/// <summary>
	/// Gets or sets the inventory item can be stocked at the specified location.
	/// </summary>
	/// <value>Whether the inventory item can be stocked at the specified location. To deactivate, set the value to false which removes an inventory item's quantities from that location, and turns off inventory at that location.</value>
	[JsonProperty("activate", Required = Required.Always)]
	public bool Activate { get; set; }

	/// <summary>
	/// Gets or sets the ID of the location to modify the inventory item's stocked status.
	/// </summary>
	/// <value>The ID of the location to modify the inventory item's stocked status.</value>
	[JsonProperty("locationId", Required = Required.Always)]
	public string? LocationId { get; set; }
}
