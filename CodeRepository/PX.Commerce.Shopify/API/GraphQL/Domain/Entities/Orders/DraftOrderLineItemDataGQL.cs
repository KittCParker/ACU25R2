using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents individual products and quantities purchased in the associated draft order.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "DraftOrderLineItem")]
[CommerceDescription(ShopifyCaptions.LineItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
public class DraftOrderLineItemDataGQL : BCAPIEntity, INode, IHasTaxLines
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// The custom applied discount.
	/// </summary>
	[JsonProperty("appliedDiscount")]
	[GraphQLField("appliedDiscount", GraphQLConstants.DataType.Object, typeof(DraftOrderAppliedDiscountGQL))]
	public DraftOrderAppliedDiscountGQL AppliedDiscount { get; set; }

	/// <summary>
	/// The discountedTotal divided by quantity, equal to the average value of the line item price per unit after discounts are applied.
	/// This value doesn't include discounts applied to the entire draft order.
	/// </summary>
	[JsonProperty("approximateDiscountedUnitPriceSet")]
	[GraphQLField("approximateDiscountedUnitPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag ApproximateDiscountedUnitPriceSet { get; set; }

	/// <summary>
	/// The price override for the line item.
	/// </summary>
	[JsonProperty("priceOverride")]
	[GraphQLField("priceOverride", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money PriceOverride { get; set; }

	/// <summary>
	/// A list of attributes that represent custom features or special requests.
	/// </summary>
	[JsonProperty("customAttributes")]
	[GraphQLField("customAttributes", GraphQLConstants.DataType.Object, typeof(Attribute))]
	[CommerceDescription(ShopifyCaptions.Properties, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[BCExternCustomField(BCConstants.OrderItemProperties)]
	public List<Attribute> CustomAttributes { get; set; }

	/// <summary>
	/// A list of attributes that represent custom features or special requests.
	/// </summary>
	[JsonProperty("customAttributesV2")]
	[GraphQLField("customAttributesV2", GraphQLConstants.DataType.Object, typeof(Attribute))]
	[CommerceDescription(ShopifyCaptions.customAttributesV2, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[BCExternCustomField(BCConstants.OrderItemPropertiesV2)]
	public List<Attribute> CustomAttributesV2 { get; set; }

	/// <summary>
	/// Whether the variant is custom.
	/// </summary>
	[JsonProperty("custom")]
	[GraphQLField("custom", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.Custom, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool Custom { get; set; }

	/// <summary>
	/// The total price with discounts applied.
	/// </summary>
	[JsonProperty("discountedTotalSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("discountedTotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag DiscountedTotalSet { get; set; }

	/// <summary>
	/// Whether the line item represents the purchase of a gift card.
	/// </summary>
	[JsonProperty("isGiftCard", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("isGiftCard", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.GiftCard, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool IsGiftCard { get; set; }

	/// <summary>
	/// The name of the product.
	/// </summary>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Name { get; set; }

	/// <summary>
	/// The number of products that were purchased.
	/// </summary>
	[JsonProperty("quantity")]
	[GraphQLField("quantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.Quantity, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int Quantity { get; set; }

	/// <summary>
	/// The total price (without discounts) of the line item, based on the original unit price of the variant x quantity.
	/// </summary>
	[JsonProperty("originalTotalSet")]
	[GraphQLField("originalTotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag OriginalTotalSet { get; set; }

	/// <summary>
	/// The variant price without any discounts applied.
	/// </summary>
	[JsonProperty("originalUnitPriceSet")]
	[GraphQLField("originalUnitPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag OriginalUnitPriceSet { get; set; }

	/// <summary>
	/// The Product object associated with this line item's variant.
	/// </summary>
	[JsonProperty("product", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL Product { get; set; }

	/// <summary>
	/// The numeric format Id of product
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.ProductId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string ProductId
	{
		get => Product?.GetNumericId();
		set { Product ??= new(); Product.SetNumericIdToGid(value); }
	}

	/// <summary>
	/// Whether physical shipping is required for the variant.
	/// </summary>
	[JsonProperty("requiresShipping")]
	[GraphQLField("requiresShipping", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.RequiresShipping, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool RequiresShipping { get; set; }

	/// <summary>
	/// The SKU number of the product variant.
	/// </summary>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("sku", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.SKU, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Sku { get; set; }

	/// <summary>
	/// Title of the item. Ignored when variantId is provided.
	/// </summary>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Title, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Title { get; set; }

	/// <summary>
	/// The total discount amount.
	/// </summary>
	[JsonProperty("totalDiscountSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalDiscountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalDiscountSet { get; set; }

	/// <summary>
	/// Whether the variant is taxable.
	/// </summary>
	[JsonProperty("taxable")]
	[GraphQLField("taxable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.Taxable, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool Taxable { get; set; }

	/// <summary>
	/// The taxes charged for this line item.
	/// </summary>
	[JsonProperty("taxLines", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("taxLines", GraphQLConstants.DataType.Object, typeof(OrderTaxLineGQL))]
	[CommerceDescription(ShopifyCaptions.TaxLine, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<OrderTaxLineGQL> TaxLines { get; set; }

	//<summary>
	/// The UUID of the draft order line item. Must be unique and consistent across requests
	/// This field is mandatory in order to manipulate drafts with bundles.
	/// </summary>
	[JsonProperty("uuid", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("uuid", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.UUID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string UUID { get; set; }

	/// <summary>
	/// Thethe product variant
	/// </summary>
	[JsonProperty("variant", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("variant", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
	public ProductVariantGQL Variant { get; set; }

	/// <summary>
	/// The name of the vendor who made the variant.
	/// </summary>
	[JsonProperty("vendor", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("vendor", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Vendor, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Vendor { get; set; }

	/// <summary>
	/// The numeric format Id of product variant
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.VariantId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string VariantId
	{
		get => Variant?.GetNumericId();
		set { Variant ??= new(); Variant.SetNumericIdToGid(value); }
	}

	/// <summary>
	/// The weight unit and value.
	/// </summary>
	[JsonProperty("weight", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("weight", GraphQLConstants.DataType.Object, typeof(WeightGQL))]
	public WeightGQL WeightGQL { get; set; }
}
