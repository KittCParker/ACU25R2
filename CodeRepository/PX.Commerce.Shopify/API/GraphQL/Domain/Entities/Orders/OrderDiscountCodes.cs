#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A discount applied to the exported order. Each discount object includes the following properties:
/// amount: The amount that's deducted from the order total. When you create an order, this value is the percentage or monetary amount to deduct. After the order is created, this property returns the calculated amount.
/// code: When the associated discount application is of type code, this property returns the discount code that was entered at checkout. Otherwise this property returns the title of the discount that was applied.
/// type: The type of discount. Default value: fixed_amount.
/// </summary>
[CommerceDescription(ShopifyCaptions.Discount, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderDiscountCode
{
	/// <summary>
	/// The amount that's deducted from the order total. When you create an order, this value is the percentage or monetary amount to deduct. After the order is created, this property returns the calculated amount.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Amount, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public decimal Amount { get; set; }

	/// <summary>
	/// The currency code 
	/// </summary>
	[JsonIgnore]
	public string? CurrencyCode { get; set; }

	/// <summary>
	/// When the associated discount application is of type code, this property returns the discount code that was entered at checkout. 
	/// Otherwise this property returns the title of the discount that was applied.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Code, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string? Code { get; set; }

	/// <summary>
	/// The type of discount. Default value: fixed_amount.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Type, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public DiscountTypeGQL? Type { get; set; }
}
