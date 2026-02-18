#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// An amount that's allocated to a line based on an associated discount application.
/// </summary>
public class DiscountAllocationGQL
{
	/// <summary>
	/// The money amount that's allocated to a line based on the associated discount application in shop and presentment currencies.
	/// </summary>
	[JsonProperty("allocatedAmountSet")]
	[GraphQLField("allocatedAmountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag? AllocatedAmountSet { get; set; }

	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.DiscountAmountPresentment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? AllocatedAmountPresentment { get => AllocatedAmountSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// The discount application that the allocated amount originated from.
	/// </summary>
	[JsonProperty("discountApplication")]
	[GraphQLField("discountApplication", GraphQLConstants.DataType.Interface, typeof(DiscountApplicationGQL))]
	public DiscountApplicationGQL? DiscountApplication { get; set; }
}
