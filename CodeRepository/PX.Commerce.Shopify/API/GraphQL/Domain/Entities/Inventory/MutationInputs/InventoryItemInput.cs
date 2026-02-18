#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for inventory item.
/// </summary>
public class InventoryItemInput
{
	/// <summary>
	/// Gets or sets the unit cost associated with the inventory item, the currency is the shop's default currency.
	/// </summary>
	/// <value>The unit cost in the shop's default currency.</value>
	[JsonProperty("cost", NullValueHandling = NullValueHandling.Ignore)]
	public decimal? Cost { get; set; }

	/// <summary>
	/// Gets or sets the ISO 3166-1 alpha-2 country code of where the item originated from.
	/// </summary>
	/// <value>The ISO 3166-1 alpha-2 country code of where the item originated from.</value>
	[JsonProperty("countryCodeOfOrigin", NullValueHandling = NullValueHandling.Ignore)]
	public string? CountryCodeOfOrigin { get; set; }

	/// <summary>
	/// Gets or sets the harmonized system code of the inventory item.
	/// </summary>
	/// <value>The harmonized system code of the inventory item.</value>
	[JsonProperty("harmonizedSystemCode", NullValueHandling = NullValueHandling.Ignore)]
	public string? HarmonizedSystemCode { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the inventory item requires shipping.
	/// </summary>
	/// <value>True if the inventory item requires shipping; otherwise - false.</value>
	[JsonProperty("requiresShipping", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IsRequireShipping { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether inventory levels are tracked for the item.
	/// </summary>
	/// <value>True if inventory levels are tracked for the item; otherwise - false.</value>
	[JsonProperty("tracked", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IsTracked { get; set; }

	/// <summary>
	/// Gets or sets the measurements of an inventory item.
	/// </summary>
	/// <value>The measurements of an inventory item.</value>
	[JsonProperty("measurement", NullValueHandling = NullValueHandling.Ignore)]
	public InventoryItemMeasurementInput? Measurement { get; set; }

	/// <summary>
	/// Gets or sets the ISO 3166-2 alpha-2 province code of where the item originated from.
	/// </summary>
	/// <value>The ISO 3166-2 alpha-2 province code of where the item originated from.</value>
	[JsonProperty("provinceCodeOfOrigin", NullValueHandling = NullValueHandling.Ignore)]
	public string? ProvinceCodeOfOrigin { get; set; }

	/// <summary>
	/// Gets or sets the inventory item SKU.
	/// </summary>
	/// <value>The inventory item SKU.</value>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	public string? Sku { get; set; }
}
