using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A payment transaction in the context of an order.
/// </summary>
[JsonObject(Description = "Order Transaction")]
[CommerceDescription(ShopifyCaptions.OrdersTransaction, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
[GraphQLObject(TypeNameInNodeInterface = "OrderTransaction")]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderTransactionGQL: BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	[CommerceDescription(ShopifyCaptions.Id, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Id { get; set; }

	/// <summary>
	/// The masked account number associated with the payment method.
	/// </summary>
	[JsonProperty("accountNumber")]
	[GraphQLField("accountNumber", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string AccountNumber { get; set; }

	/// <summary>
	/// The amount and currency of the transaction in shop and presentment currencies.
	/// </summary>
	[JsonProperty("amountSet")]
	[GraphQLField("amountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag AmountSet { get; set; }

	/// <summary>
	/// Proxy field for <see cref="AmountSet.PresentmentMoney.Amount"/>.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Amount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? AmountPresentment { get => AmountSet?.PresentmentMoney?.Amount; }

	/// <summary>
	/// Proxy field for <see cref="AmountSet.PresentmentMoney.CurrencyCode"/>.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Currency, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string CurrencyPresentment { get => AmountSet?.PresentmentMoney?.CurrencyCode; }

	/// <summary>
	/// Authorization code associated with the transaction.
	/// </summary>
	[JsonProperty("authorizationCode")]
	[GraphQLField("authorizationCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Authorization, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string AuthorizationCode { get; set; }

	/// <summary>
	/// The time when the authorization expires. This field is available only to stores on a Shopify Plus plan and is populated only for Shopify Payments authorizations.
	/// </summary>
	[JsonProperty("authorizationExpiresAt")]
	[GraphQLField("authorizationExpiresAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? AuthorizationExpiresAt { get; set; }

	/// <summary>
	/// Date and time when the transaction was created.
	/// </summary>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.DateCreated, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? DateCreatedAt { get; set; }

	/// <summary>
	/// A standardized error code, independent of the payment provider.
	/// </summary>
	[JsonProperty("errorCode")]
	[GraphQLField("errorCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.ErrorCode, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string ErrorCode { get; set; }

	/// <summary>
	/// The transaction fees charged on the order transaction. Only present for Shopify Payments transactions.
	/// </summary>
	[JsonProperty("fees")]
	[GraphQLField("fees", GraphQLConstants.DataType.Object, typeof(OrderTransactionFeeGQL))]
	public List<OrderTransactionFeeGQL> Fees { get; set; }

	/// <summary>
	/// The human-readable payment gateway name used to process the transaction.
	/// </summary>
	[JsonProperty("formattedGateway")]
	[GraphQLField("formattedGateway", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string FormattedGateway { get; set; }

	/// <summary>
	/// The payment gateway used to process the transaction.
	/// </summary>
	[JsonProperty("gateway")]
	[GraphQLField("gateway", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Gateway, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Gateway { get; set; }

	/// <summary>
	/// The kind of transaction.
	/// </summary>
	/// <example><see cref="OrderTransactionTypeGQL.Authorization"/></example>
	[JsonProperty("kind")]
	[GraphQLField("kind", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Kind, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Kind { get; set; }

	/// <summary>
	/// The proxy field for the physical location where a retail order is created or completed,
	/// except for draft POS orders completed via the "mark as paid" flow in Admin, which return null.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.LocationId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string LocationId { get => Order?.RetailLocation?.Id; }

	/// <summary>
	/// Whether the transaction can be manually captured.
	/// </summary>
	[JsonProperty("manuallyCapturable")]
	[GraphQLField("manuallyCapturable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? ManuallyCapturable { get; set; }

	/// <summary>
	/// Specifies the available amount with currency to refund on the gateway. This value is only available for transactions of type SuggestedRefund.
	/// </summary>
	[JsonProperty("maximumRefundableV2")]
	[GraphQLField("maximumRefundableV2", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money MaximumRefundableV2 { get; set; }

	/// <summary>
	/// The associated order.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL Order { get; set; }

	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.OrderId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string OrderId { get => Order?.Id; set => Order = new OrderDataGQL { Id = value }; }

	/// <summary>
	/// The associated parent transaction, for example the authorization of a capture.
	/// </summary>
	[JsonProperty("parentTransaction")]
	[GraphQLField("parentTransaction", GraphQLConstants.DataType.Object, typeof(OrderTransactionGQL))]
	public OrderTransactionGQL ParentTransaction { get; set; }

	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.ParentId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string ParentId { get => ParentTransaction?.Id; set => ParentTransaction = new OrderTransactionGQL { Id = value }; }

	/// <summary>
	/// The payment details for the transaction.
	/// </summary>
	[JsonProperty("paymentDetails")]
	[GraphQLField("paymentDetails", GraphQLConstants.DataType.Union, typeof(PaymentDetails), PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.PaymentDetail, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public PaymentDetails PaymentDetails { get; set; }

	/// <summary>
	/// The payment ID associated with the transaction.
	/// </summary>
	[JsonProperty("paymentId")]
	[GraphQLField("paymentId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string PaymentId { get; set; }

	/// <summary>
	/// Date and time when the transaction was processed.
	/// </summary>
	[JsonProperty("processedAt")]
	[GraphQLField("processedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.ProcessedAt, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? ProcessedAt { get; set; }

	/// <summary>
	/// The transaction receipt that the payment gateway attaches to the transaction. The value of this field depends on which payment gateway processed the transaction.
	/// </summary>
	[JsonProperty("receiptJson")]
	[GraphQLField("receiptJson", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Receipt, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
	public JToken ReceiptJson { get; set; }

	/// <summary>
	/// The settlement currency.
	/// </summary>
	[JsonProperty("settlementCurrency")]
	[GraphQLField("settlementCurrency", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string SettlementCurrency { get; set; }

	/// <summary>
	/// The rate used when converting the transaction amount to settlement currency.
	/// </summary>
	/// <example>
	/// For example, if 1 PresentmentCurrency = 0.71642000 ShopCurrency, then SettlementCurrencyRate = 0.71642000.
	/// </example>
	[JsonProperty("settlementCurrencyRate")]
	[GraphQLField("settlementCurrencyRate", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
	public decimal? SettlementCurrencyRate { get; set; }

	/// <summary>
	/// Proxy field for the unique POS or third party order identifier.
	/// </summary>
	[CommerceDescription(ShopifyCaptions.SourceName, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	[JsonIgnore]
	public string SourceName { get => Order?.SourceName; }

	/// <summary>
	/// The status of this transaction.
	/// </summary>
	/// <example><see cref="OrderTransactionStatusGQL.Pending"/></example>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Status, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Status { get; set; }

	/// <summary>
	/// Whether the transaction is a test transaction.
	/// </summary>
	[JsonProperty("test")]
	[GraphQLField("test", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.TestTransaction, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? Test { get; set; }

	/// <summary>
	/// The ID for the user who was logged into the Shopify POS device when the order was processed, if applicable.
	/// </summary>
	[JsonProperty("user", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("user", GraphQLConstants.DataType.Object, typeof(StaffMemberGQL))]
	public StaffMemberGQL User { get; set; }

	/// <summary>
	/// Gets the proxy field for <see cref="User.Id"/>.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.UserId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string UserId {
		get => User?.Id;
	}

	/// <summary>
	/// Specifies the available amount with currency to capture on the gateway in shop and presentment currencies. Only available when an amount is capturable or manually mark as paid.
	/// </summary>
	[JsonProperty("totalUnsettledSet")]
	[GraphQLField("totalUnsettledSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalUnsettledSet { get; set; }

	/// <summary>
	/// Gets or sets the <see cref="TotalUnsettledSet?.PresentmentMoney?.Amount"/>.
	/// </summary>
	[JsonIgnore]
	public decimal? TotalUnsettledPresentment {
		get => TotalUnsettledSet?.PresentmentMoney?.Amount;
		set => TotalUnsettledSet = new MoneyBag { PresentmentMoney = new Money { Amount = value }};
	}

	/// <summary>
	/// Gets or sets the virtual field for the last transaction kind.
	/// </summary>
	///<example><see cref="OrderTransactionTypeGQL.Authorization"/></example>
	[JsonIgnore]
	public string LastKind { get; set; }

	/// <summary>
	/// Gets or sets the virtual field for the last transaction action.
	/// </summary>
	[JsonIgnore]
	[IncludeInHash]
	public string Action { get; set; }

	/// <summary>
	/// Gets the proxy field for <see cref="ProcessedAt"/>.
	/// </summary>
	[JsonIgnore]
	public DateTime? DateModifiedAt { get => ProcessedAt; }
}
