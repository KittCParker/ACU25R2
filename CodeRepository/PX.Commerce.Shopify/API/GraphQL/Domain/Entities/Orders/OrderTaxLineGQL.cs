using System.ComponentModel;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

[JsonObject(Description = "Order Tax Line")]
[Description(ShopifyCaptions.TaxLine)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderTaxLineGQL: BCAPIEntity
{
	/// <summary>
	/// Whether the channel that submitted the tax line is liable for remitting. A value of null indicates unknown liability for this tax line.
	/// </summary>
	[JsonProperty("channelLiable")]
	[GraphQLField("channelLiable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? ChannelLiable { get; set; }

	/// <summary>
	/// The amount of tax, in shop and presentment currencies, after discounts and before returns.
	/// </summary>
	[JsonProperty("priceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("priceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag PriceSet { get; set; } = new MoneyBag();

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="PriceSet"/> and represents the amount in Shop currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TaxLineAmount, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? TaxAmount { get => PriceSet?.ShopMoney?.Amount; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="PriceSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.TaxAmountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? TaxAmountPresentment {
		get => PriceSet?.PresentmentMoney?.Amount;
		set => PriceSet.PresentmentMoney.Amount = value;
	}

	/// <summary>
	/// The proportion of the line item price that the tax represents as a decimal.
	/// </summary>
	[JsonProperty("rate")]
	[GraphQLField("rate", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
	[CommerceDescription(ShopifyCaptions.TaxRate, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? Rate { get; set; }

	/// <summary>
	/// The proportion of the line item price that the tax represents as a percentage.
	/// </summary>
	[JsonProperty("ratePercentage")]
	[GraphQLField("ratePercentage", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
	public decimal? RatePercentage { get; set; }

	/// <summary>
	/// The name of the tax.
	/// </summary>
	[JsonProperty("title")]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.TaxName, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Title { get; set; }
}
