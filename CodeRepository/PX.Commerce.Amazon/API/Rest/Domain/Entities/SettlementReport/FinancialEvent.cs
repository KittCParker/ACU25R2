#nullable enable
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Represents the base financial event external entity.
/// </summary>
[CommerceDescription(AmazonCaptions.SettlementTransaction, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
public abstract class FinancialEvent : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the amazon order id the financial event belongs to.
	/// </summary>
	/// <remarks>The order and refund related financial events usually have order id.</remarks>
	[CommerceDescription(AmazonCaptions.OrderId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? AmazonOrderId { get; set; }

	/// <summary>
	/// Gets or sets the amazon order id the financial event belongs to.
	/// </summary>
	[CommerceDescription(AmazonCaptions.MarketplaceName, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? MarketplaceName { get; set; }

	/// <summary>
	/// Gets or sets the event posted date time.
	/// </summary>
	[CommerceDescription(AmazonCaptions.PostedDate, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public DateTime? PostedDate { get; set; }

	/// <summary>
	/// Gets or sets the currency code of the transaction.
	/// </summary>
	public string? CurrencyCode { get; set; }

	/// <summary>
	/// Gets or sets the number of events grouped in this event.
	/// </summary>
	public int CountGroupedEvents { get; set; }

	/// <summary>
	/// Gets or sets the total event amount.
	/// </summary>
	public abstract decimal EventAmount { get; }

	/// <summary>
	/// Gets or sets the event type.
	/// </summary>
	public abstract FinancialEventType EventType { get; }
}
