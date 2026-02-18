using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Get or Set a refund of the Order
/// </summary>
[GraphQLObject(NodeName = "refund")]
[JsonObject(Description = "Order Refund")]
[CommerceDescription(ShopifyCaptions.Refund, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderRefundGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// The date and time when the draft order was created in Shopify.
	/// </summary>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.DateCreated, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public DateTime? DateCreatedAt { get; set; }

	/// <summary>
	/// The ID of the corresponding resource in the REST Admin API.
	/// </summary>
	[JsonProperty("legacyResourceId")]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.LegacyResourceID, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public long? LegacyResourceId { get; set; }

	/// <summary>
	/// The text of an optional note that a shop owner can attach to the draft order.
	/// </summary>
	[JsonProperty("note", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("note", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Note, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Note { get; set; }

	/// <summary>
	/// The total amount across all transactions for the refund, in shop and presentment currencies.
	/// </summary>
	[JsonProperty("totalRefundedSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalRefundedSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalRefundedSet { get; set; }

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="TotalRefundedSet"/> and represents the amount in presentment currency
	/// </summary>
	[JsonIgnore]
	public decimal? TotalRefundedPresentment { get => TotalRefundedSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// The date and time when the draft order was last changed. The format is YYYY-MM-DD HH:mm:ss. For example, 2016-02-05 17:04:01.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.DateModified, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public DateTime? UpdatedAt { get; set; }

	#region Connections

	/// <summary>
	/// The order adjustments that are attached with the refund.
	/// </summary>
	[JsonProperty("orderAdjustments")]
	[GraphQLField("orderAdjustments", GraphQLConstants.DataType.Connection, typeof(OrderAdjustmentGQL))]
	public Connection<OrderAdjustmentGQL> OrderAdjustments { get; set; }

	/// <summary>
	/// Proxy field, link to <see cref="OrderAdjustments"/> and represents the list of DiscountApplicationGQL instance.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.OrderAdjustment, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public IEnumerable<OrderAdjustmentGQL> OrderAdjustmentsList { get => OrderAdjustments?.Nodes; }

	/// <summary>
	/// The list of refunded line Items.
	/// </summary>
	[JsonProperty("refundLineItems")]
	[GraphQLField("refundLineItems", GraphQLConstants.DataType.Connection, typeof(OrderRefundLineItemGQL))]
	public Connection<OrderRefundLineItemGQL> RefundLineItems { get; set; }

	/// <summary>
	/// Proxy field, link to <see cref="RefundLineItems"/> and represents the list of DiscountApplicationGQL instance.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.RefundItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public IEnumerable<OrderRefundLineItemGQL> RefundLineItemsList { get => RefundLineItems?.Nodes; }

	/// <summary>
	/// The RefundShippingLine resources attached to the refund.
	/// </summary>
	[JsonProperty("refundShippingLines")]
	[GraphQLField("refundShippingLines", GraphQLConstants.DataType.Connection, typeof(OrderRefundShippingLineGQL))]
	public Connection<OrderRefundShippingLineGQL> RefundShippingLines { get; set; }

	/// <summary>
	/// Proxy field, link to <see cref="RefundShippingLines"/> and represents the list of DiscountApplicationGQL instance.
	/// </summary>
	[JsonIgnore]
	public IEnumerable<OrderRefundShippingLineGQL> RefundShippingLinesList { get => RefundShippingLines?.Nodes; }

	/// <summary>
	/// The transactions associated with the refund.
	/// </summary>
	[JsonProperty("transactions")]
	[GraphQLField("transactions", GraphQLConstants.DataType.Connection, typeof(OrderTransactionGQL))]
	public Connection<OrderTransactionGQL> Transactions { get; set; }

	/// <summary>
	/// Proxy field, link to <see cref="Transactions"/> and represents the list of DiscountApplicationGQL instance.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Transactions, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public IEnumerable<OrderTransactionGQL> TransactionsList { get => Transactions?.Nodes; }

	#endregion
}
