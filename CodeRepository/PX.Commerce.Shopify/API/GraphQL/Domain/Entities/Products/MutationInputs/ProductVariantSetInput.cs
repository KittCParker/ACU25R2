#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product variant to create or update.
/// </summary>
public class ProductVariantSetInput
{
	/// <summary>
	/// Gets or sets the value of the barcode associated with the product.
	/// </summary>
	/// <value>The value of the barcode associated with the product.</value>
	[JsonProperty("barcode", NullValueHandling = NullValueHandling.Ignore)]
	public string? Barcode { get; set; }

	/// <summary>
	/// Gets or sets the variant identifier.
	/// </summary>
	/// <value>The variant identifier.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the value, that defines whether customers are allowed to place an order for the product variant when it's out of stock. 
	/// </summary>
	/// <value>The inventory policy.</value>
	/// <remarks>The values to use are here <see cref="InventoryPolicy"/>.</remarks>
	[JsonProperty("inventoryPolicy", NullValueHandling = NullValueHandling.Ignore)]
	public string? InventoryPolicy { get; set; }

	/// <summary>
	/// Gets or sets the inventory quantities at each location where the variant is stocked.
	/// </summary>
	/// <value>The inventory quantities at each location where the variant is stocked.</value>
	[JsonProperty("inventoryQuantities", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<ProductSetInventoryInput>? InventoryQuantities { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether a tax is charged when the product variant is sold.
	/// </summary>
	/// <value>True if a tax is charged when the product variant is sold; otherwise - false.</value>
	[JsonProperty("taxable", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IsTaxable { get; set; }

	/// <summary>
	/// Gets or sets the additional customizable information about the product variant.
	/// </summary>
	/// <value>The additional customizable information about the product variant.</value>
	[JsonProperty("metafields", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<MetafieldInput>? Metafields { get; set; }

	/// <summary>
	/// Gets or sets the custom properties that a shop owner uses to define product variants.
	/// </summary>
	/// <value>The custom properties that a shop owner uses to define product variants.</value>
	[JsonProperty("optionValues", Required = Required.Always)]
	public IEnumerable<VariantOptionValueInput>? OptionValues { get; set; }

	/// <summary>
	/// Gets or set the compare at (original) price value.
	/// </summary>
	/// <value>The compare at (original) price.</value>
	[JsonProperty("compareAtPrice", NullValueHandling = NullValueHandling.Ignore)]
	public decimal? OriginalPrice { get; set; }

	/// <summary>
	/// Gets or sets the order of the product variant in the list of product variants.
	/// </summary>
	/// <value>The order of the product variant in the list of product variants.</value>
	/// <remarks>The first position in the list is 1.</remarks>
	[JsonProperty("position", NullValueHandling = NullValueHandling.Ignore)]
	public int? Position { get; set; }

	/// <summary>
	/// Gets or set the price of the variant.
	/// </summary>
	/// <value>The price of the variant.</value>
	[JsonProperty("price", NullValueHandling = NullValueHandling.Ignore)]
	public decimal? Price { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether a product variant requires components.
	/// </summary>
	/// <value>True if the product variant requires components.</value>
	[JsonProperty("requiresComponents", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RequiresComponents { get; set; }

	/// <summary>
	/// Gets or sets the SKU for the variant.
	/// </summary>
	/// <value>The SKU for the variant.</value>
	/// <remarks>Case-sensitive string.</remarks>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	public string? SKU { get; set; }

	/// <summary>
	/// Gets or sets the tax code for the product variant.
	/// </summary>
	/// <value>The tax code for the product variant.</value>
	[JsonProperty("taxCode", NullValueHandling = NullValueHandling.Ignore)]
	public string? TaxCode { get; set; }
}
