#nullable enable

using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields for a transaction to create for an order.
/// </summary>
public class OrderCreateOrderTransactionInput
{
	/// <summary>
	/// The amount of the transaction.
	/// </summary>
	[JsonProperty("amountSet", Required = Required.Always)]
	public MoneyBagInput? AmountSet { get; set; }

	/// <summary>
	/// The authorization code associated with the transaction.
	/// </summary>
	[JsonProperty("authorizationCode", NullValueHandling = NullValueHandling.Ignore)]
	public string? AuthorizationCode { get; set; }

	/// <summary>
	/// The ID of the device used to process the transaction.
	/// </summary>
	[JsonProperty("deviceId", NullValueHandling = NullValueHandling.Ignore)]
	public string? DeviceId { get; set; }

	/// <summary>
	/// The name of the gateway the transaction was issued through.
	/// </summary>
	[JsonProperty("gateway", NullValueHandling = NullValueHandling.Ignore)]
	public string? Gateway { get; set; }

	/// <summary>
	/// The ID of the gift card used for this transaction.
	/// </summary>
	[JsonProperty("giftCardId", NullValueHandling = NullValueHandling.Ignore)]
	public string? GiftCardId { get; set; }

	/// <summary>
	/// The kind of transaction. Default is SALE.
	/// </summary>
	[JsonProperty("kind", NullValueHandling = NullValueHandling.Ignore)]
	public string Kind { get; set; } = OrderTransactionTypeGQL.Sale;

	/// <summary>
	/// The ID of the location where the transaction was processed.
	/// </summary>
	[JsonProperty("locationId", NullValueHandling = NullValueHandling.Ignore)]
	public string? LocationId { get; set; }

	/// <summary>
	/// The date and time when the transaction was processed.
	/// </summary>
	[JsonProperty("processedAt", NullValueHandling = NullValueHandling.Ignore)]
	public DateTime? ProcessedAt { get; set; }

	/// <summary>
	/// The transaction receipt that the payment gateway attaches to the transaction.
	/// </summary>
	[JsonProperty("receiptJson", NullValueHandling = NullValueHandling.Ignore)]
	public string? ReceiptJson { get; set; }

	/// <summary>
	/// The status of the transaction. Default is SUCCESS.
	/// </summary>
	[JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
	public string Status { get; set; } = OrderTransactionStatusGQL.Success;

	/// <summary>
	/// Whether the transaction is a test transaction. Default is false.
	/// </summary>
	[JsonProperty("test", NullValueHandling = NullValueHandling.Ignore)]
	public bool Test { get; set; } = false;

	/// <summary>
	/// The ID of the user who processed the transaction.
	/// </summary>
	[JsonProperty("userId", NullValueHandling = NullValueHandling.Ignore)]
	public string? UserId { get; set; }
}

