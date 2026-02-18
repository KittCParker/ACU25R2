using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product.
/// </summary>
[JsonObject(Description = "Product")]
[GraphQLObject(NodeName = "product", ConnectionName = "products")]
[CommerceDescription(ShopifyCaptions.Product, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
public class ProductDataGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// Gets or sets the description of the product, complete with HTML formatting.
	/// </summary>
	/// <value>The description of the product, complete with HTML formatting.</value>
	[JsonProperty("descriptionHtml")]
	[GraphQLField("descriptionHtml", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.BodyHTML, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string BodyHTML { get; set; }

	/// <summary>
	/// Gets or sets the list of product item categories.
	/// </summary>
	/// <value>The list of product item categories.</value>
	[JsonIgnore]
	public List<string> Categories { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the product was created.
	/// </summary>
	/// <value>The date and time when the product was created.</value>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the product was published to the Online Store.
	/// </summary>
	/// <value>The date and time when the product was published to the Online Store.</value>
	[JsonProperty("publishedAt")]
	[GraphQLField("publishedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.PublishedAt, FieldFilterStatus.Filterable, FieldMappingStatus.Skipped)]
	public DateTime? DataPublishedAt { get; set; }

	/// <summary>
	/// Gets or sets the product's SEO description.
	/// </summary>
	/// <value>The product's SEO description.</value>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.GlobalDescriptionTag, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	public string GlobalDescriptionTag
	{
		get => this.Seo?.Description;
		set
		{
			if (this.Seo is null)
				this.Seo = new();
			this.Seo.Description = value;
		}
	}

	/// <summary>
	/// Gets or sets the product's SEO title.
	/// </summary>
	/// <value>The product's SEO title.</value>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.GlobalTitleTage, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	public string GlobalTitleTag
	{
		get => this.Seo?.Title;
		set
		{
			if (this.Seo is null)
				this.Seo = new();
			this.Seo.Title = value;
		}
	}

	/// <summary>
	/// Gets or sets the unique human-friendly string of the product's title.
	/// </summary>
	/// <value>The unique human-friendly string of the product's title.</value>
	[JsonProperty("handle")]
	[GraphQLField("handle", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Handle { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the product has only a single variant with the default option and value.
	/// </summary>
	/// <value>True if the product has the only variant and it is the default one; false if the product has more than one variant or the only one is not a default one.</value>
	[JsonProperty("hasOnlyDefaultVariant")]
	[GraphQLField("hasOnlyDefaultVariant", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool HasOnlyDefaultVariant { get; set; }

	/// <summary>
	/// Gets or sets the connection to the metafields that belong to the resource.
	/// </summary>
	/// <value>The connection to the metafields that belong to the resource.</value>
	[JsonProperty("metafields")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL))]
	public Connection<MetafieldGQL> MetafieldsConnection { get; set; }

	/// <summary>
	/// Gets or sets the media connection associated with the product.
	/// </summary>
	/// <value>The media connection associated with the product.</value>
	[JsonProperty("media")]
	[GraphQLField("media", GraphQLConstants.DataType.Connection, typeof(MediaGQL), IsConnectionWithAbstractType = true)]
	public Connection<MediaGQL> MediaConnection { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the product is a gift card.
	/// </summary>
	/// <value>True if the product is a gift card; otherwise - false.</value>
	[JsonProperty("isGiftCard")]
	[GraphQLField("isGiftCard", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? IsGiftCard { get; set; }

	/// <summary>
	/// Gets or sets the list of custom product options and option values.
	/// </summary>
	/// <value>The list of custom product options and option values.</value>
	[JsonProperty("options")]
	[GraphQLField("options", GraphQLConstants.DataType.Object, typeof(ProductOptionGQL))]
	[CommerceDescription(ShopifyCaptions.ProductOptions, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
	public IEnumerable<ProductOptionGQL> Options { get; set; }

	/// <summary>
	/// Gets or sets the product type specified by the merchant.
	/// </summary>
	/// <value>The product type specified by the merchant.</value>
	[JsonProperty("productType")]
	[GraphQLField("productType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.ProductType, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	public string ProductType { get; set; }

	/// <summary>
	/// Gets or sets the product SEO information.
	/// </summary>
	/// <value>The product SEO information.</value>
	[JsonProperty("seo")]
	[GraphQLField("seo", GraphQLConstants.DataType.Object, typeof(SEOGQL))]
	public SEOGQL Seo { get; set; }
	/// <summary>
	/// Gets or sets the product status.
	/// </summary>
	/// <value>The product status.</value>
	/// <remarks>This controls visibility across all channels.
	/// The values to use are here <see cref="ProductStatusGQL"/>.</remarks>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Status, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string Status { get; set; }

	/// <summary>
	/// Gets or sets the comma separated list of tags associated with the product.
	/// </summary>
	/// <value>The comma separated list of tags associated with the product.</value>
	[JsonProperty("tags")]
	[GraphQLField("tags", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public IEnumerable<string> Tags { get; set; }

	/// <summary>
	/// Represents virtual property for the tags string.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Tags, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string TagsString
	{
		get => this.Tags != null ? string.Join(BCConstants.Comma, this.Tags) : string.Empty;
		set => this.Tags = value?
			.Split([BCConstants.Comma], StringSplitOptions.RemoveEmptyEntries)?
			.Select(tag => tag.Trim());
	}

	/// <summary>
	/// Gets or sets the theme template used when viewing the product in a store.
	/// </summary>
	/// <value>The theme template used when viewing the product in a store.</value>
	[JsonProperty("templateSuffix")]
	[GraphQLField("templateSuffix", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.TemplateSuffix, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	public string TemplateSuffix { get; set; }

	/// <summary>
	/// Gets or sets the title of the product.
	/// </summary>
	/// <value>The title of the product.</value>
	[JsonProperty("title")]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Title, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	public string Title { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the product was last modified.
	/// </summary>
	/// <value>The date and time when the product was last modified.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the connection to variants associated with the product.
	/// </summary>
	/// <value>The connection to variants associated with the product.</value>
	[JsonProperty("variants")]
	[GraphQLField("variants", GraphQLConstants.DataType.Connection, typeof(ProductVariantGQL))]
	public Connection<ProductVariantGQL> VariantsConnection { get; set; }

	/// <summary>
	/// Gets or sets the number of variants that are associated with the product in GQL container.
	/// </summary>
	/// <value>The number of variants that are associated with the product in GQL container.</value>
	[JsonProperty("variantsCount")]
	[GraphQLField("variantsCount", GraphQLConstants.DataType.Object, typeof(CountGQL))]
	public CountGQL VariantsCountGQL { get; set; }

	/// <summary>
	/// Gets or sets the name of the product's vendor.
	/// </summary>
	/// <value>The name of the product's vendor.</value>
	[JsonProperty("vendor")]
	[GraphQLField("vendor", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Vendor, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string Vendor { get; set; }

	/// <summary>
	/// Set the product will be published or unpublished.
	/// </summary>
	/// <remarks>Can be set to true to publish or set false to unpublish the product from all Store channels.</remarks>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Published, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public bool? Published { get; set; }

	#region Logic
	/// <summary>
	/// Defines if the variants exist for this product. 
	/// </summary>
	/// <returns>True if there are variants for this product; otherwise - false.</returns>
	[JsonIgnore]
	public bool HasVariants => this.VariantsCount > 0 || this.Variants.Count > 0;

	/// <summary>
	/// Defines if the product is template item. 
	/// </summary>
	/// <value>True if the product is template item; otherwise - false.</value>
	[JsonIgnore]
	public bool IsTemplateItem => !this.HasOnlyDefaultVariant;

	/// <summary>
	/// Gets or sets the list of media associated with the product.
	/// </summary>
	/// <value>The list of media associated with the product.</value>
	/// <remarks>The proxy property of the <see cref="ProductDataGQL.MediaConnection"/>.</remarks>
	[JsonIgnore]
	public List<MediaGQL> Medias
	{
		get
		{
			this.MediaConnection ??= new Connection<MediaGQL>();

			if (this.MediaConnection.Nodes is not null)
				return this.MediaConnection.Nodes;

			return this.MediaConnection.Nodes = [];
		}
		set
		{
			if (value is null)
			{
				this.MediaConnection = null;
			}
			else
			{
				this.MediaConnection ??= new Connection<MediaGQL>();
				this.MediaConnection.Nodes = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the list of metafields that belong to the resource.
	/// </summary>
	/// <value>The list of metafields that belong to the resource.</value>
	/// <remarks>The proxy property of the <see cref="ProductDataGQL.MetafieldsConnection"/>.</remarks>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Metafields, mappingStatus: FieldMappingStatus.ImportAndExport)]
	[BCExternCustomField(BCConstants.ShopifyMetaFields)]
	public List<MetafieldGQL> Metafields
	{
		get
		{
			this.MetafieldsConnection ??= new Connection<MetafieldGQL>();

			if (this.MetafieldsConnection.Nodes is not null)
				return this.MetafieldsConnection.Nodes;

			return this.MetafieldsConnection.Nodes = [];
		}
		set
		{
			if (value is null)
			{
				this.MetafieldsConnection = null;
			}
			else
			{
				this.MetafieldsConnection ??= new Connection<MetafieldGQL>();
				this.MetafieldsConnection.Nodes = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the list of variants associated with the product.
	/// </summary>
	/// <value>The list of variants associated with the product.</value>
	/// <remarks>The proxy property of the <see cref="ProductDataGQL.VariantsConnection"/>.</remarks>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.ProductVariants, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public List<ProductVariantGQL> Variants
	{
		get
		{
			this.VariantsConnection ??= new Connection<ProductVariantGQL>();

			if (this.VariantsConnection.Nodes is not null)
				return this.VariantsConnection.Nodes;

			return this.VariantsConnection.Nodes = [];
		}
		set
		{
			if (value is null)
			{
				this.VariantsConnection = null;
			}
			else
			{
				this.VariantsConnection ??= new Connection<ProductVariantGQL>();
				this.VariantsConnection.Nodes = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the number of variants that are associated with the product in GQL container.
	/// </summary>
	/// <value>The number of variants that are associated with the product in GQL container.</value>
	/// <remarks>The proxy property of the <see cref="ProductDataGQL.VariantsCountGQL"/>.</remarks>
	[JsonIgnore]
	public int VariantsCount
	{
		get
		{
			if (this.VariantsCountGQL is null || !this.VariantsCountGQL.Count.HasValue)
				return 0;

			return this.VariantsCountGQL.Count.Value;
		}
	}
	#endregion
}
