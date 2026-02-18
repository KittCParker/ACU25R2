#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product update.
/// </summary>
public class ProductUpdateInput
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
	/// Gets or sets the product type specified by the merchant.
	/// </summary>
	/// <value>The product type specified by the merchant.</value>
	[JsonProperty("productType", NullValueHandling = NullValueHandling.Ignore)]
	public string? ProductType { get; set; }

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
	/// Gets or sets the name of the product's vendor.
	/// </summary>
	/// <value>The name of the product's vendor.</value>
	[JsonProperty("vendor", NullValueHandling = NullValueHandling.Ignore)]
	public string? Vendor { get; set; }
}
