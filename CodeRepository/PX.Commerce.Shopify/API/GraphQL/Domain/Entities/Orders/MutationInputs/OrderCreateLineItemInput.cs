#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields for a line item to create for an order.
/// </summary>
public class OrderCreateLineItemInput
{
	/// <summary>
	/// The handle of a fulfillment service that stocks the product variant belonging to a line item.
	/// </summary>
	[JsonProperty("fulfillmentService", NullValueHandling = NullValueHandling.Ignore)]
	public string? FulfillmentService { get; set; }

	/// <summary>
	/// Whether the item is a gift card. If true, then the item is not taxed or considered for shipping charges.
	/// Default: false.
	/// </summary>
	[JsonProperty("giftCard", NullValueHandling = NullValueHandling.Ignore)]
	public bool? GiftCard { get; set; } = false;

	/// <summary>
	/// The price of the item before discounts have been applied in the shop currency.
	/// </summary>
	[JsonProperty("priceSet", NullValueHandling = NullValueHandling.Ignore)]
	public MoneyBagInput? PriceSet { get; set; }

	/// <summary>
	/// The ID of the product that the line item belongs to.
	/// Can be null if the original product associated with the order is deleted at a later date.
	/// </summary>
	[JsonProperty("productId", NullValueHandling = NullValueHandling.Ignore)]
	public string? ProductId { get; set; }

	/// <summary>
	/// An array of custom information for the item that has been added to the cart.
	/// </summary>
	[JsonProperty("properties", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<PropertyInput>? Properties { get; set; }

	/// <summary>
	/// The number of items that were purchased.
	/// </summary>
	[JsonProperty("quantity", Required = Required.Always)]
	public int? Quantity { get; set; }

	/// <summary>
	/// Whether the item requires shipping.
	/// Default: false.
	/// </summary>
	[JsonProperty("requiresShipping", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RequiresShipping { get; set; } = false;

	/// <summary>
	/// The item's SKU (stock keeping unit).
	/// </summary>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	public string? Sku { get; set; }

	/// <summary>
	/// Whether the item was taxable.
	/// Default: true.
	/// </summary>
	[JsonProperty("taxable", NullValueHandling = NullValueHandling.Ignore)]
	public bool? Taxable { get; set; } = true;

	/// <summary>
	/// A list of tax line objects, each of which details a tax applied to the item.
	/// </summary>
	[JsonProperty("taxLines", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<OrderCreateTaxLineInput>? TaxLines { get; set; }

	/// <summary>
	/// The title of the product.
	/// </summary>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string? Title { get; set; }

	/// <summary>
	/// The ID of the product variant.
	/// </summary>
	[JsonProperty("variantId", NullValueHandling = NullValueHandling.Ignore)]
	public string? VariantId { get; set; }

	/// <summary>
	/// The title of the product variant.
	/// </summary>
	[JsonProperty("variantTitle", NullValueHandling = NullValueHandling.Ignore)]
	public string? VariantTitle { get; set; }

	/// <summary>
	/// The name of the item's supplier.
	/// </summary>
	[JsonProperty("vendor", NullValueHandling = NullValueHandling.Ignore)]
	public string? Vendor { get; set; }
}

