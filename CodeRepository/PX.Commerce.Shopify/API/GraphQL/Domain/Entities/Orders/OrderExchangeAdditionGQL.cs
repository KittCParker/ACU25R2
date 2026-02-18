using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

[JsonObject(Description = "Order Exchange Addition")]
[CommerceDescription(ShopifyCaptions.OrderExchangeAddition, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[Obsolete("Shopify have deprecated Exchangev2 api and are planning to remove in 2026-4. This class will be removed in 2025R2.")]
public class OrderExchangeAdditionGQL : BCAPIEntity
{
	/// <summary>
	/// The list of new items for the exchange.
	/// </summary>
	[JsonProperty("lineItems", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("lineItems", GraphQLConstants.DataType.Object, typeof(OrderExchangeLineItemGQL))]
	[CommerceDescription(ShopifyCaptions.LineItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<OrderExchangeLineItemGQL> LineItems { get; set; }

/// <summary>
/// The subtotal of the items being added, including discounts.
/// </summary>
[JsonProperty("subtotalPriceSet", NullValueHandling = NullValueHandling.Ignore)]
[GraphQLField("subtotalPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
public MoneyBag SubtotalPriceSet { get; set; }

[JsonIgnore]
public decimal? SubtotalPricePresentment { get => SubtotalPriceSet?.PresentmentMoney?.Amount; }

/// <summary>
/// The total price of the items being added, including discounts and taxes.
/// </summary>
[JsonProperty("totalPriceSet", NullValueHandling = NullValueHandling.Ignore)]
[GraphQLField("totalPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
public MoneyBag TotalPriceSet { get; set; }

[JsonIgnore]
public decimal? TotalPriceSetPresentment { get => TotalPriceSet?.PresentmentMoney?.Amount; }

/// <summary>
/// The summary of all taxes of the items being added.
/// </summary>
[JsonProperty("taxLines", NullValueHandling = NullValueHandling.Ignore)]
[GraphQLField("taxLines", GraphQLConstants.DataType.Object, typeof(OrderTaxLineGQL))]
[CommerceDescription(ShopifyCaptions.TaxLine, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
public List<OrderTaxLineGQL> TaxLines { get; set; }
}
