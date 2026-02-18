using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents individual products and quantities purchased in the associated order.
/// </summary>
[JsonObject(Description = "Order Line Item")]
[CommerceDescription(ShopifyCaptions.LineItem, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
[GraphQLObject(TypeNameInNodeInterface = "LineItem")]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderLineItemGQL : BaseOrderLineItemGQL, IHasTaxLines
{
	/// <summary>
	/// The line item's quantity, minus the removed quantity.
	/// </summary>
	[JsonProperty("currentQuantity")]
	[GraphQLField("currentQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.CurrentQuantity, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int CurrentQuantity { get; set; }

	/// <summary>
	/// A list of attributes that represent custom features or special requests.
	/// </summary>
	[JsonProperty("customAttributes")]
	[GraphQLField("customAttributes", GraphQLConstants.DataType.Object, typeof(Attribute))]
	[CommerceDescription(ShopifyCaptions.Properties, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[BCExternCustomField(BCConstants.OrderItemProperties)]
	public List<Attribute> CustomAttributes { get; set; }

	/// <summary>
	/// The discounts that have been allocated onto the line item by discount applications, not including order edits and refunds.
	/// </summary>
	[JsonProperty("discountAllocations")]
	[GraphQLField("discountAllocations", GraphQLConstants.DataType.Object, typeof(DiscountAllocationGQL))]
	[CommerceDescription(ShopifyCaptions.DiscountAllocation, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<DiscountAllocationGQL> DiscountAllocations { get; set; }

	/// <summary>
	/// The total line price after discounts are applied, in shop and presentment currencies.
	/// </summary>
	[JsonProperty("discountedTotalSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("discountedTotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag DiscountedTotalSet { get; set; }

	/// <summary>
	/// Gets or sets <see cref="DiscountedUnitPriceSet"/> presentmentMoney amount.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TotalDiscountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? DiscountedTotalPresentment {
		get => DiscountedTotalSet?.PresentmentMoney?.Amount;
		set => DiscountedTotalSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// The approximate unit price of the line item in shop and presentment currencies. This value includes discounts applied to refunded and removed quantities.
	/// </summary>
	[JsonProperty("discountedUnitPriceAfterAllDiscountsSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("discountedUnitPriceAfterAllDiscountsSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag DiscountedUnitPriceAfterAllDiscountsSet { get; set; }

	/// <summary>
	/// The approximate split price of a line item unit, in shop and presentment currencies. This value doesn't include discounts applied to the entire order.
	/// </summary>
	[JsonProperty("discountedUnitPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("discountedUnitPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag DiscountedUnitPriceSet { get; set; }

	/// <summary>
	/// Proxy field to be compatible with old RestAPI field.
	/// Link to <see cref="DiscountedUnitPriceSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	public decimal? DiscountedUnitPricePresentment {
		get => DiscountedUnitPriceSet?.PresentmentMoney?.Amount;
		set => DiscountedUnitPriceSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// Whether the line item represents the purchase of a gift card.
	/// </summary>
	[JsonProperty("isGiftCard", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("isGiftCard", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.GiftCard, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool IsGiftCard { get; set; }

	/// <summary>
	/// Whether the line item can be edited or not.
	/// </summary>
	[JsonProperty("merchantEditable", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("merchantEditable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool MerchantEditable { get; set; }

	/// <summary>
	/// The total number of units that can't be fulfilled. For example, if items have been refunded, or the item is not something that can be fulfilled, like a tip.
	/// Please see the FulfillmentOrder object for more fulfillment details.
	/// </summary>
	[JsonProperty("nonFulfillableQuantity")]
	[GraphQLField("nonFulfillableQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int NonFulfillableQuantity { get; set; }

	/// <summary>
	/// The total price in shop and presentment currencies, without discounts applied. This value is based on the unit price of the variant x quantity.
	/// </summary>
	[JsonProperty("originalTotalSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("originalTotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag OriginalTotalSet { get; set; }

	/// <summary>
	/// Proxy field to be compatible with old RestAPI field.
	/// Link to <see cref="OriginalTotalSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	public decimal? OriginalTotalPresentment {
		get => OriginalTotalSet?.PresentmentMoney?.Amount;
		set => OriginalTotalSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// The variant unit price without discounts applied, in shop and presentment currencies.
	/// </summary>
	[JsonProperty("originalUnitPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("originalUnitPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag OriginalUnitPriceSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="OriginalUnitPriceSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Price, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? Price { get => OriginalUnitPriceSet?.ShopMoney?.Amount; }

	/// <summary>
	/// Proxy field to be compatible with old RestAPI field.
	/// Link to <see cref="OriginalUnitPriceSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.PricePresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? OriginalUnitPricePresentment {
		get => OriginalUnitPriceSet?.PresentmentMoney?.Amount;
		set => OriginalUnitPriceSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// The line item's quantity, minus the removed quantity.
	/// </summary>
	[JsonProperty("refundableQuantity")]
	[GraphQLField("refundableQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int RefundableQuantity { get; set; }

	/// <summary>
	/// Whether physical shipping is required for the variant.
	/// </summary>
	[JsonProperty("requiresShipping")]
	[GraphQLField("requiresShipping", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.RequiresShipping, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool RequiresShipping { get; set; }

	/// <summary>
	/// Whether the line item can be restocked.
	/// </summary>
	[JsonProperty("restockable")]
	[GraphQLField("restockable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool Restockable { get; set; }

	/// <summary>
	/// The variant SKU number.
	/// </summary>
	[JsonProperty("sku", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("sku", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.SKU, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Sku { get; set; }

	/// <summary>
	/// The taxes charged for this line item.
	/// </summary>
	[JsonProperty("taxLines", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("taxLines", GraphQLConstants.DataType.Object, typeof(OrderTaxLineGQL))]
	[CommerceDescription(ShopifyCaptions.TaxLine, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<OrderTaxLineGQL> TaxLines { get; set; }

	/// <summary>
	/// Whether the variant is taxable.
	/// </summary>
	[JsonProperty("taxable")]
	[GraphQLField("taxable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.Taxable, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public bool Taxable { get; set; }

	/// <summary>
	/// Title of the item. Ignored when variantId is provided.
	/// </summary>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Title, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Title { get; set; }

	/// <summary>
	/// The total amount of the discount that's allocated to the line item, in the shop and presentment currencies. This field must be explicitly set using draft orders, Shopify scripts, or the API.
	/// </summary>
	[JsonProperty("totalDiscountSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalDiscountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalDiscountSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TotalDiscountSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TotalDiscount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? TotalDiscount { get => TotalDiscountSet?.ShopMoney?.Amount; }

	/// <summary>
	/// Proxy field to be compatible with old RestAPI field.
	/// Link to <see cref="TotalDiscountSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TotalDiscountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? TotalDiscountPresentment {
		get => TotalDiscountSet?.PresentmentMoney?.Amount;
		set => TotalDiscountSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// In shop and presentment currencies, the total price of the unfulfilled quantity for the line item. This value doesn't include discounts.
	/// </summary>
	[JsonProperty("unfulfilledOriginalTotalSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("unfulfilledOriginalTotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag UnfulfilledOriginalTotalSet { get; set; }

	/// <summary>
	/// The number of units not yet fulfilled.
	/// </summary>
	[JsonProperty("unfulfilledQuantity")]
	[GraphQLField("unfulfilledQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int UnfulfilledQuantity { get; set; }

	/// <summary>
	/// Thethe product variant
	/// </summary>
	[JsonProperty("variant", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("variant", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
	public ProductVariantGQL Variant { get; set; }

	/// <summary>
	/// The title of the variant at time of order creation.
	/// </summary>
	[JsonProperty("variantTitle", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("variantTitle", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.VariantTitle, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string VariantTitle { get; set; }

	/// <summary>
	/// The name of the vendor who made the variant.
	/// </summary>
	[JsonProperty("vendor", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("vendor", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Vendor, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Vendor { get; set; }

	/// <summary>
	/// It's a virtual field represents the fulfill location for the line item.
	/// The value comes from the FulfillmentOrder data. If the FulfillmentOrders data isn't fetched with Order, the value is empty
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.LocationId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string LocationId { get; set; }

	/// <summary>
	/// The numeric format Id of product variant
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.VariantId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string VariantId {
		get => Variant?.GetNumericId();
		set { Variant ??= new(); Variant.SetNumericIdToGid(value); }
	}

	/// <summary>
	/// The numeric format Id of product
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.ProductId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string ProductId {
		get => Product?.GetNumericId();
		set { Product ??= new(); Product.SetNumericIdToGid(value); }
	}

	/// <summary>
	/// The Product object associated with this line item's variant.
	/// </summary>
	[JsonProperty("product", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL Product { get; set; }
}
