using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The order-level discount applied to a draft order.
/// </summary>
[CommerceDescription(ShopifyCaptions.AppliedDiscount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
public class DraftOrderAppliedDiscountGQL : BCAPIEntity
{
	/// <summary>
	/// The amount of money discounted, with values shown in both shop currency and presentment currency.
	/// </summary>
	[JsonProperty("amountSet")]
	[GraphQLField("amountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag AmountSet { get; set; }

	/// <summary>
	/// Gets or sets <see cref="AmountSet"/> presentmentMoney amount.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Amount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? DiscountedTotalPresentment
	{
		get => AmountSet?.PresentmentMoney?.Amount;
		set => AmountSet = new MoneyBag { PresentmentMoney = new Money { Amount = value } };
	}

	/// <summary>
	/// Description of the order-level discount.
	/// </summary>
	[JsonProperty("description")]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Description, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Description { get; set; }

	/// <summary>
	/// Name of the order-level discount.
	/// </summary>
	[JsonProperty("title")]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Title, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Title { get; set; }

	/// <summary>
	/// The order level discount amount. If valueType is "percentage", then value is the percentage discount.
	/// </summary>
	[JsonProperty("value")]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
	[CommerceDescription(ShopifyCaptions.Value, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? Value { get; set; }

	/// <summary>
	/// Type of the order-level discount.
	/// </summary>
	[JsonProperty("valueType", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("valueType", GraphQLConstants.DataType.Enum, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.ValueType, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public DraftOrderAppliedDiscountType ValueType { get; set; }
}
