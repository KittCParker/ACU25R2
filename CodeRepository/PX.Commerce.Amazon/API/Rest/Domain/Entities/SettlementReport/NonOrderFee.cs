#nullable enable

using PX.Commerce.Core;
using System;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Represents the not order not refund related financial event external entity.
/// </summary>
[CommerceDescription(AmazonCaptions.NonOrderFee, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
public class NonOrderFee : FinancialEvent
{
	/// <summary>
	/// Gets or sets the event amount.
	/// </summary>
	[CommerceDescription("Amount", FieldFilterStatus.Filterable)]
	public decimal? Amount { get; set; }

	/// <summary>
	/// Gets or sets the fee description.
	/// </summary>
	[CommerceDescription("Description", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? FeeDescription { get; set; }

	/// <summary>
	/// Gets or sets the event posted date time.
	/// </summary>
	[CommerceDescription("Posted-date", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public new DateTime? PostedDate { get; set; }

	/// <summary>
	/// Gets or sets the mapped entry type.
	/// </summary>
	public string? EntryType { get; set; }

	/// <inheritdoc/>
	public override decimal EventAmount => Amount ?? decimal.Zero;

	/// <inheritdoc/>
	public override FinancialEventType EventType => FinancialEventType.Other;
}
