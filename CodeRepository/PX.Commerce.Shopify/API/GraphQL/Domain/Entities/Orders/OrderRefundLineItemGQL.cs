using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A line item that's included in a refund.
/// </summary>
[JsonObject(Description = "Order Refund Line Item")]
[CommerceDescription(ShopifyCaptions.RefundItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderRefundLineItemGQL: BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	[CommerceDescription(ShopifyCaptions.Id, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Id { get; set; }

	/// <summary>
	/// The LineItem resource associated to the refunded line item.
	/// </summary>
	[JsonProperty("lineItem", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("lineItem", GraphQLConstants.DataType.Object, typeof(OrderLineItemGQL))]
	[CommerceDescription(ShopifyCaptions.LineItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public OrderLineItemGQL LineItem { get; set; }

	/// <summary>
	/// The ID of the related line item in the order.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.LineItemId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string LineItemId => LineItem.GetNumericId();

	/// <summary>
	/// The inventory restock location.
	/// </summary>
	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(LocationGQL))]
	public LocationGQL Location { get; set; }

	/// <summary>
	/// The price of a refunded line item in shop and presentment currencies.
	/// </summary>
	[JsonProperty("priceSet")]
	[GraphQLField("priceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag PriceSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="PriceSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	public decimal? PricePresentment { get => PriceSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// The quantity of a refunded line item.
	/// </summary>
	[JsonProperty("quantity")]
	[GraphQLField("quantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.Quantity, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int Quantity { get; set; }

	/// <summary>
	/// The type of restock for the refunded line item.
	/// </summary>
	[JsonProperty("restockType", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("restockType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.RestockType, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string RestockType { get; set; }

	/// <summary>
	/// Whether the refunded line item was restocked. Not applicable in the context of a SuggestedRefund.
	/// </summary>
	[JsonProperty("restocked")]
	[GraphQLField("restocked", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool Restocked { get; set; }

	/// <summary>
	/// The subtotal price of a refunded line item in shop and presentment currencies.
	/// </summary>
	[JsonProperty("subtotalSet")]
	[GraphQLField("subtotalSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag SubtotalSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="SubtotalSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Subtotal, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? Subtotal => SubtotalSet?.ShopMoney?.Amount;

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="SubtotalSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.SubtotalPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? SubtotalPresentment { get => SubtotalSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// The total tax charged on a refunded line item in shop and presentment currencies.
	/// </summary>
	[JsonProperty("totalTaxSet")]
	[GraphQLField("totalTaxSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalTaxSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TotalTaxSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TotalTax, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? TotalTax => TotalTaxSet?.ShopMoney?.Amount;

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TotalTaxSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TotalTaxPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? TotalTaxPresentment { get => TotalTaxSet?.PresentmentMoney?.Amount; }
}
