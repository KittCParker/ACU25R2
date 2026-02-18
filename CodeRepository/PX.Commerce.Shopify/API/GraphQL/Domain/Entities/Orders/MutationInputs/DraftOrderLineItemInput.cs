using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields used to create a line item for a draft order.
/// </summary>
public class OrderLineItemInput
{
	/// <summary>
	/// Discount which will be applied to the line item.
	/// </summary>
	[JsonProperty("appliedDiscount", NullValueHandling = NullValueHandling.Ignore)]
	public DraftOrderAppliedDiscountInput AppliedDiscount { get; set; }

	/// <summary>
	/// Represents a generic custom attribute using a key value pair.
	/// </summary>
	[JsonProperty("customAttributes", NullValueHandling = NullValueHandling.Ignore)]
	public List<AttributeInput> CustomAttributes { get; set; }

	/// <summary>
	/// The price in presentment currency, without any discounts applied, for a custom line item.
	/// If this value is provided, original_unit_price will be ignored. This field is ignored when variantId is provided..
	/// Note: All presentment currencies for a single draft should be the same and match the presentment currency of the draft order.
	/// </summary>
	[JsonProperty("originalUnitPriceWithCurrency", NullValueHandling = NullValueHandling.Ignore)]
	public MoneyInput OriginalUnitPriceWithCurrency { get; set; }

	/// <summary>
	/// The number of products that were purchased.
	/// </summary>
	[JsonProperty("quantity")]
	public int Quantity { get; set; }

	/// <summary>
	/// Whether physical shipping is required. This value is ignored when variantId is provided.
	/// </summary>
	[JsonProperty("requiresShipping", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RequiresShipping { get; set; }

	/// <summary>
	/// The SKU number of the item. This value is ignored when variantId is provided.
	/// </summary>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	public string Sku { get; set; }

	/// <summary>
	/// Whether the item is taxable. This value is ignored when variantId is provided.
	/// </summary>
	[JsonProperty("taxable", NullValueHandling = NullValueHandling.Ignore)]
	public bool? Taxable { get; set; }

	/// <summary>
	/// Title of the item. Ignored when variantId is provided.
	/// </summary>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; set; }

	/// <summary>
	/// The UUID of the draft order line item. Must be unique and consistent across requests. This field is mandatory in order to manipulate drafts with bundles.
	/// </summary>
	[JsonProperty("uuid", NullValueHandling = NullValueHandling.Ignore)]
	public string Uuid { get; set; }

	/// <summary>
	/// The ID of the product variant corresponding to the line item. Null if custom line item. Required if product variant line item.
	/// </summary>
	[JsonProperty("variantId", NullValueHandling = NullValueHandling.Ignore)]
	public string VariantId { get; set; }

	/// <summary>
	/// Specifies the weight unit and value inputs. This value is ignored when variantId is provided.
	/// </summary>
	[JsonProperty("weight", NullValueHandling = NullValueHandling.Ignore)]
	public WeightInput Weight { get; set; }
}
