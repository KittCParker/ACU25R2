#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product set.
/// </summary>
public class ProductSetInput
{
	/// <summary>
	/// Gets or sets the ID of the category associated with the product.
	/// </summary>
	/// <value>The ID of the category associated with the product.</value>
	[JsonProperty("category", NullValueHandling = NullValueHandling.Ignore)]
	public string? Category { get; set; }

	/// <summary>
	/// Gets or sets the description of the product, complete with HTML formatting.
	/// </summary>
	/// <value>The description of the product, complete with HTML formatting.</value>
	[JsonProperty("descriptionHtml", NullValueHandling = NullValueHandling.Ignore)]
	public string? DescriptionHtml { get; set; }

	/// <summary>
	/// Gets or sets the theme template used when viewing the gift card in a store.
	/// </summary>
	/// <value>The theme template used when viewing the gift card in a store.</value>
	[JsonProperty("giftCardTemplateSuffix", NullValueHandling = NullValueHandling.Ignore)]
	public string? GiftCardTemplateSuffix { get; set; }

	/// <summary>
	/// Gets or sets the unique human-friendly string of the product's title.
	/// </summary>
	/// <value>The unique human-friendly string of the product's title.</value>
	[JsonProperty("handle", NullValueHandling = NullValueHandling.Ignore)]
	public string? Handle { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the product is a gift card.
	/// </summary>
	/// <value>True if the product is a gift card.</value>
	[JsonProperty("giftCard", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IsGiftCard { get; set; }

	/// <summary>
	/// Gets or sets the product globally-unique identifier.
	/// </summary>
	/// <value>The product globally-unique identifier.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the list of metafields that belong to the resource.
	/// </summary>
	/// <value>The list of metafields that belong to the resource.</value>
	[JsonProperty("metafields", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<MetafieldInput>? Metafields { get; set; }

	/// <summary>
	/// Gets or sets the list of custom product options and option values.
	/// </summary>
	/// <value>The list of custom product options and option values.</value>
	[JsonProperty("productOptions", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<OptionSetInput>? Options { get; set; }

	/// <summary>
	/// Gets or sets the product type specified by the merchant.
	/// </summary>
	/// <value>The product type specified by the merchant.</value>
	[JsonProperty("productType", NullValueHandling = NullValueHandling.Ignore)]
	public string? ProductType { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether a redirect is required after a new handle has been provided.
	/// </summary>
	/// <value>If true, then the old handle is redirected to the new one automatically.</value>
	[JsonProperty("redirectNewHandle", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RedirectNewHandle { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the product can only be purchased with a selling plan (subscription).
	/// </summary>
	/// <value>Products that are sold exclusively on subscription can only be created on online stores.
	/// If set to true on an already existing product, then the product will be marked unavailable on channels that don't support subscriptions.</value>
	[JsonProperty("requiresSellingPlan", NullValueHandling = NullValueHandling.Ignore)]
	public bool? RequiresSellingPlan { get; set; }

	/// <summary>
	/// Gets or sets the product SEO information.
	/// </summary>
	/// <value>The product SEO information.</value>
	[JsonProperty("seo", NullValueHandling = NullValueHandling.Ignore)]
	public SEOInput? SEO { get; set; }

	/// <summary>
	/// Gets or sets the product status.
	/// </summary>
	/// <value>The product status.</value>
	/// <remarks>The values to use are here <see cref="ProductStatusGQL"/>.</remarks>
	[JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
	public string? Status { get; set; }

	/// <summary>
	/// Gets or sets the comma separated list of tags associated with the product.
	/// </summary>
	/// <value>The comma separated list of tags associated with the product.</value>
	[JsonProperty("tags", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<string>? Tags { get; set; }

	/// <summary>
	/// Gets or sets the theme template used when viewing the product in a store.
	/// </summary>
	/// <value>The theme template used when viewing the product in a store.</value>
	[JsonProperty("templateSuffix", NullValueHandling = NullValueHandling.Ignore)]
	public string? TemplateSuffix { get; set; }

	/// <summary>
	/// Gets or sets the title of the product.
	/// </summary>
	/// <value>The title of the product.</value>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string? Title { get; set; }

	/// <summary>
	/// Gets or sets the list of variants associated with the product.
	/// </summary>
	/// <value>The list of variants associated with the product.</value>
	[JsonProperty("variants", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<ProductVariantSetInput>? ProductVariants { get; set; }

	/// <summary>
	/// Gets or sets the name of the product's vendor.
	/// </summary>
	/// <value>The name of the product's vendor.</value>
	[JsonProperty("vendor", NullValueHandling = NullValueHandling.Ignore)]
	public string? Vendor { get; set; }
}
