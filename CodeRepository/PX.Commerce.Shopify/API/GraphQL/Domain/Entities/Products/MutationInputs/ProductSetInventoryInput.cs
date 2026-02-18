#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for a product inventory information.
/// </summary>
public class ProductSetInventoryInput
{
	/// <summary>
	/// Gets or sets the ID of the location of the inventory quantity being set.
	/// </summary>
	/// <value>The ID of the location of the inventory quantity.</value>
	[JsonProperty("locationId", NullValueHandling = NullValueHandling.Ignore, Required = Required.Always)]
	public string? LocationId { get; set; }

	/// <summary>
	/// Gets or sets the name of the inventory quantity being set.
	/// </summary>
	/// <value>The name of the inventory quantity being set.</value>
	/// <remarks>The available values are in the <see cref="ProductInventoryName"/>.</remarks>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore, Required = Required.Always)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the values to which each quantities will be set.
	/// </summary>
	/// <value>The values to which each quantities will be set.</value>
	[JsonProperty("quantity", NullValueHandling = NullValueHandling.Ignore, Required = Required.Always)]
	public int? Quantity { get; set; }
}
