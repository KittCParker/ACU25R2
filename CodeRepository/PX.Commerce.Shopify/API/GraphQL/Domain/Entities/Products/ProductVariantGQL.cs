using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Shopify.Utilities;
using PX.Objects.Common;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product variant.
/// </summary>
[JsonObject(Description = "Product -> Product Variant")]
[GraphQLObject(NodeName = "productVariant", ConnectionName = "productVariants")]
[CommerceDescription(ShopifyCaptions.ProductVariants, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
public class ProductVariantGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// Gets or set the barcode.
	/// </summary>
	/// <value>The barcode.</value>
	[JsonProperty("barcode")]
	[GraphQLField("barcode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Barcode, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public virtual string Barcode { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the variant was created.
	/// </summary>
	/// <value>The date and time when the variant was created.</value>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime CreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the weight in grams.
	/// </summary>
	/// <value>The weight in grams.</value>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.Grams, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public virtual decimal? Grams
	{
		get => this.InventoryItem?.Measurement?.Weight?.ConvertTo(WeightUnitGQL.Grams);
		set
		{
			this.InventoryItem.Measurement.Weight.Value = value;
			this.InventoryItem.Measurement.Weight.Unit = GraphQL.WeightUnitGQL.Grams;
		}
	}

	/// <summary>
	/// Gets or sets the inventory item.
	/// </summary>
	/// <value>The inventory item.</value>
	[JsonProperty("inventoryItem")]
	[GraphQLField("inventoryItem", GraphQLConstants.DataType.Object, typeof(InventoryItemGQL))]
	public InventoryItemGQL InventoryItem { get; set; } = new();

	/// <summary>
	/// Gets or sets the value, that defines whether customers are allowed to place an order for the product variant when it's out of stock. 
	/// </summary>
	/// <value>The inventory policy.</value>
	/// <remarks>The values to use are here <see cref="InventoryPolicyGQL"/>.</remarks>
	[JsonProperty("inventoryPolicy")]
	[GraphQLField("inventoryPolicy", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.InventoryPolicy, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public virtual string InventoryPolicy { get; set; }

	/// <summary>
	/// Gets or sets the inventory quantity.
	/// </summary>
	/// <value>The inventory quantity.</value>
	[JsonProperty("inventoryQuantity")]
	[GraphQLField("inventoryQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int? InventoryQuantity { get; set; }

	/// <summary>
	/// Gets or set the compare at (original) price value.
	/// </summary>
	/// <value>The compare at (original) price.</value>
	[JsonProperty("compareAtPrice")]
	[GraphQLField("compareAtPrice", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Money)]
	[CommerceDescription(ShopifyCaptions.RetailPrice, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public virtual decimal? OriginalPrice { get; set; }

	/// <summary>
	/// The order of the product variant in the list of product variants. The first position in the list is 1. The position of variants is indicated by the order in which they are listed.
	/// </summary>
	[JsonIgnore]
	public int? Position { get; set; }

	/// <summary>
	/// Gets or set the price of the product variant in the default shop currency.
	/// </summary>
	/// <value>The price of the product variant in the default shop currency.</value>
	[JsonProperty("price")]
	[GraphQLField("price", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Money)]
	[CommerceDescription(ShopifyCaptions.SalePrice, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public decimal? Price { get; set; }

	/// <summary>
	/// Gets or sets the product the variant relates to.
	/// </summary>
	/// <value>The product the variant relates to.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL Product { get; set; } = new();

	/// <summary>
	/// Gets or sets the value that defines if the inventory item requires shipping.
	/// </summary>
	/// <value>True if the inventory item requires shipping.; otherwise - false.</value>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.RequiresShipping, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public bool? RequiresShipping
	{
		get => this.InventoryItem.IsRequireShipping;
		set => this.InventoryItem.IsRequireShipping = value;
	}			

	/// <summary>
	/// Gets or sets the list of product options applied to the variant.
	/// </summary>
	/// <value>The list of product options applied to the variant.</value>
	[JsonProperty("selectedOptions")]
	[GraphQLField("selectedOptions", GraphQLConstants.DataType.Object, typeof(SelectedOptionGQL))]
	public IEnumerable<SelectedOptionGQL> SelectedOptions { get; set; }

	/// <summary>
	/// Gets or sets the variant SKU internal. 
	/// </summary> 
	/// <value>The variant SKU internal.</value>
	/// <remarks>Used for serialization/deserialization purpose. To get/set SKU please use <see cref="Sku"/>.</remarks>
	[JsonProperty("sku")]
	[GraphQLField("sku", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string SkuInternal { get; set; }

	/// <summary>
	/// Gets or sets the variant SKU.
	/// </summary>
	/// <value>The variant SKU.</value>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.SKU, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
	public string Sku
	{
		get
		{
			return this.SkuInternal;
		}
		set
		{
			this.SkuInternal = value;
			this.InventoryItem.Sku = value;
		}
	}

	/// <summary>
	/// Gets or sets the value that defines whether a tax is charged when the product variant is sold.
	/// </summary>
	/// <value>True if a tax is charged when the product variant is sold; otherwise - false.</value>
	[JsonProperty("taxable")]
	[GraphQLField("taxable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.Taxable, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public bool? Taxable { get; set; }

	/// <summary>
	/// Gets or sets the tax code for the product variant.
	/// </summary>
	/// <value>The tax code for the product variant.</value>
	[Obsolete(Messages.ItemIsObsoleteAndWillBeRemoved2026R2)]
	public string TaxCode { get; set; }

	/// <summary>
	/// Gets or sets the title of the product variant.
	/// </summary>
	/// <value>The title of the product variant.</value>
	[JsonProperty("title")]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Title, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string Title { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the variant was last modified.
	/// </summary>
	/// <value>The date and time when the variant was last modified.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the weight of the product variant in the unit system specified with weight unit.
	/// </summary>
	/// <value>The weight of the product variant in the unit system specified with weight unit.</value>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.Weight, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public decimal? Weight
	{
		get => this.InventoryItem?.Measurement?.Weight?.Value;
		set => this.InventoryItem.Measurement.Weight.Value = value;
	}

	/// <summary>
	/// Gets or sets the unit of measurement that applies to the product variant's weight.
	/// </summary>
	/// <remarks>The proxy property to support previous customer mappings.</remarks>
	[CommerceDescription(ShopifyCaptions.WeightUnit, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string WeightUnit
	{
		get => this.InventoryItem?.Measurement?.Weight?.Unit;
		set => this.InventoryItem.Measurement.Weight.Unit = value;
	}

	/// <summary>
	/// Gets or sets the connection to the metafields that belong to the resource.
	/// </summary>
	/// <value>The connection to the metafields that belong to the resource.</value>
	[JsonProperty("metafields")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL))]
	public Connection<MetafieldGQL> VariantMetafieldsConnection { get; set; }

	/// <summary>
	/// Gets or sets the list of metafields that belong to the resource.
	/// </summary>
	/// <value>The list of metafields that belong to the resource.</value>
	/// <remarks>The proxy property of the <see cref="ProductVariantGQL.VariantMetafieldsConnection"/>.</remarks>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Metafields, mappingStatus: FieldMappingStatus.Export)]
	[BCExternCustomField(BCConstants.ShopifyMetaFields)]
	public List<MetafieldGQL> VariantMetafields
	{
		get
		{
			this.VariantMetafieldsConnection ??= new Connection<MetafieldGQL>();

			if (this.VariantMetafieldsConnection.Nodes is not null)
				return this.VariantMetafieldsConnection.Nodes;

			return this.VariantMetafieldsConnection.Nodes = [];
		}
		set
		{
			if (value is null)
			{
				this.VariantMetafieldsConnection = null;
			}
			else
			{
				this.VariantMetafieldsConnection ??= new Connection<MetafieldGQL>();
				this.VariantMetafieldsConnection.Nodes = value;
			}
		}
	}
}
