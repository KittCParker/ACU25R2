#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for inventory item measurement.
/// </summary>
public class InventoryItemMeasurementInput
{
	/// <summary>
	/// Gets or sets the weight of the inventory item.
	/// </summary>
	/// <value>The weight of the inventory item.</value>
	[JsonProperty("weight", NullValueHandling = NullValueHandling.Ignore)]
	public WeightInput? Weight { get; set; }

	/// <summary>
	/// Defines if the <see cref="InventoryItemMeasurementInput.Weight"/> to be serialized.
	/// </summary>
	public bool ShouldSerializeWeight() => this.Weight?.IsValid == true;
}
