#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product variant creation/update.
/// </summary>
public class ProductVariantInput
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
	/// Gets or sets the inventory item.
	/// </summary>
	/// <value>The inventory item.</value>
	[JsonProperty("inventoryItem", NullValueHandling = NullValueHandling.Ignore)]
	public InventoryItemInput? InventoryItem { get; set; }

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
	public IEnumerable<InventoryLevelInput>? InventoryQuantities { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether a tax is charged when the product variant is sold.
	/// </summary>
	/// <value>True if a tax is charged when the product variant is sold; otherwise - false.</value>
	[JsonProperty("taxable", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IsTaxable { get; set; }

	/// <summary>
	/// Gets or sets the ID of the media to associate with the variant.
	/// </summary>
	/// <value>The ID of the media to associate with the variant.</value>
	/// <remarks>This field can only be used in mutations that create media images and must match one of the IDs being created on the product.
	/// This field only accepts one value.</remarks>
	[JsonProperty("mediaId", NullValueHandling = NullValueHandling.Ignore)]
	public string? MediaId { get; set; }

	/// <summary>
	/// Gets or sets the URL of the media to associate with the variant.
	/// </summary>
	/// <value>The URL of the media to associate with the variant.</value>
	/// <remarks>This field can only be used in mutations that create media images and must match one of the URLs being created on the product.
	/// This field only accepts one value.</remarks>
	[JsonProperty("mediaSrc", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<string>? MediaSrc { get; set; }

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
	[JsonProperty("options", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<string>? Options { get; set; }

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
	/// Gets or sets the product id to create the variant for.
	/// </summary>
	/// <value>The product id to create the variant for.</value>
	[JsonProperty("productId", NullValueHandling = NullValueHandling.Ignore)]
	public string? ProductId { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether a product variant requires components.
	/// </summary>
	/// <value>True if the product variant requires components.</value>
	[JsonProperty("requiresComponents", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RequiresComponents { get; set; }

	/// <summary>
	/// Gets or sets the tax code for the product variant.
	/// </summary>
	/// <value>The tax code for the product variant.</value>
	[JsonProperty("taxCode", NullValueHandling = NullValueHandling.Ignore)]
	public string? TaxCode { get; set; }
}
