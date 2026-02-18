#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Represents the settlement report (financial group) external entity.
/// </summary>
[CommerceDescription(AmazonCaptions.SettlementReport, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
public class SettlementReport : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the financial event group id.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.SettlementReportId, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? FinancialEventGroupId { get; set; }

	/// <summary>
	/// Gets or sets the processing status.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.ProcessingStatus, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public ProcessingStatus? ProcessingStatus { get; set; }

	/// <summary>
	/// Gets or sets the fund transfer status.
	/// </summary>
	[CommerceDescription(AmazonCaptions.FundTansferStatus, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? FundTransferStatus { get; set; }

	/// <summary>
	/// Gets or sets the currency code the financial group transactions have.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.CurrencyCode, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? CurrencyCode { get; set; }

	/// <summary>
	/// Gets or sets the financial group original total amount.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.OriginalTotal, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? OriginalTotal { get; set; }

	/// <summary>
	/// Gets or sets the funds transfer date.
	/// </summary>
	[CommerceDescription(AmazonCaptions.FundTransferDate, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? FundTransferDate { get; set; }

	/// <summary>
	/// Gets or sets the financial group trace id.
	/// </summary>
	[CommerceDescription(AmazonCaptions.TraceId, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? TraceId { get; set; }

	/// <summary>
	/// Gets or sets the financial group account tail.
	/// </summary>
	[CommerceDescription(AmazonCaptions.AccountTail, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? AccountTail { get; set; }

	/// <summary>
	/// Gets or sets the financial group beginning balance.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.BeginningBalance, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public decimal? BeginningBalance { get; set; }

	/// <summary>
	/// Gets or sets the financial group start date.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.FinancialEventGroupStart, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? FinancialEventGroupStart { get; set; }

	/// <summary>
	/// Gets or sets the financial group end date.
	/// </summary>
	[IncludeInHash]
	[CommerceDescription(AmazonCaptions.FinancialEventGroupEnd, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? FinancialEventGroupEnd { get; set; }

	/// <summary>
	/// Gets or sets the list of financial events the financial event group contains.
	/// </summary>
	[CommerceDescription(AmazonCaptions.SettlementTransactions, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public List<FinancialEvent>? FinancialEvents { get; set; }

	/// <summary>
	/// Creates a new instance of the <see cref="SettlementReport"/> basing on the specified <paramref name="financialEventGroup"/>.
	/// </summary>
	/// <param name="financialEventGroup">The financial group that contains data to fill the settlement report.</param>
	/// <returns>A new instance of the <see cref="SettlementReport"/> filled with data.</returns>
	public static SettlementReport CreateFrom(FinancialEventGroup financialEventGroup)
	{
		return new SettlementReport
		{
			FinancialEventGroupId = financialEventGroup.FinancialEventGroupId,
			ProcessingStatus = financialEventGroup.ProcessingStatus,
			FundTransferStatus = financialEventGroup.FundTransferStatus,
			CurrencyCode = financialEventGroup.BeginningBalance.CurrencyCode,
			OriginalTotal = financialEventGroup.OriginalTotal?.CurrencyAmount,
			FundTransferDate = financialEventGroup.FundTransferDate,
			TraceId = financialEventGroup.TraceId,
			AccountTail = financialEventGroup.AccountTail,
			BeginningBalance = financialEventGroup.BeginningBalance?.CurrencyAmount,
			FinancialEventGroupStart = financialEventGroup.FinancialEventGroupStart,
			FinancialEventGroupEnd = financialEventGroup.FinancialEventGroupEnd,
		};
	}
}
