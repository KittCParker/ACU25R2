using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// An order adjustment accounts for refunded shipping costs or the difference between calculated and actual refund amount.
/// </summary>
[JsonObject(Description = "Order Adjustment")]
[CommerceDescription(ShopifyCaptions.OrderAdjustment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
[GraphQLObject(TypeNameInNodeInterface = "OrderAdjustment")]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderAdjustmentGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	[CommerceDescription(ShopifyCaptions.Id, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Id { get; set; }

	/// <summary>
	/// The amount of the order adjustment in shop and presentment currencies.
	/// </summary>
	[JsonProperty("amountSet")]
	[GraphQLField("amountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag AmountSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="AmountSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Amount, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? Amount { get => AmountSet?.ShopMoney?.Amount; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="AmountSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.AmountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? AmountPresentment { get => AmountSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// An optional reason that explains a discrepancy between calculated and actual refund amounts.
	/// </summary>
	[JsonProperty("reason")]
	[GraphQLField("reason", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Reason, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Reason { get; set; }

	/// <summary>
	/// The tax amount of the order adjustment in shop and presentment currencies.
	/// </summary>
	[JsonProperty("taxAmountSet")]
	[GraphQLField("taxAmountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TaxAmountSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TaxAmountSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TaxAmount, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? TaxAmount { get => TaxAmountSet?.ShopMoney?.Amount; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TaxAmountSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TaxAmountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? TaxAmountPresentment { get => TaxAmountSet?.PresentmentMoney?.Amount; }
}
