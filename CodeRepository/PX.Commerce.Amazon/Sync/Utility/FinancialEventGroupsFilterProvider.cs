#nullable enable
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Data;
using System;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides a functionality to get financial group filter.
/// </summary>
public class FinancialEventGroupsFilterProvider : IGetFinancialGroupFilter
{
	private FinancialEventGroupsFilter GetFinancialEventGroupsFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncDateFrom, string currency)
	{
		var filter = new FinancialEventGroupsFilter() { StoreCurrency = currency };

		if (!maxDateTime.HasValue)
			maxDateTime = DateTime.UtcNow;

		if (!minDateTime.HasValue)
			minDateTime = maxDateTime.Value.AddDays(-ApiRestrictions.FinancialGroupDaysLimit);

		if (syncDateFrom.HasValue && minDateTime < syncDateFrom && syncDateFrom < maxDateTime)
			minDateTime = syncDateFrom;

		if (syncDateFrom.HasValue && syncDateFrom > maxDateTime)
			throw new PXException(AmazonMessages.FinancialGroupSyncFromDateLaterTheSepcifiedRange, minDateTime, maxDateTime, syncDateFrom.Value.Date);

		if ((maxDateTime.Value - minDateTime.Value).TotalDays > ApiRestrictions.FinancialGroupDaysLimit)
			throw new PXException(AmazonMessages.FinancialGroupFilterDateRangeExceedsTreshold);

		if (maxDateTime >= DateTime.UtcNow.AddMinutes(ApiRestrictions.FinancialGroupMinutesLimit) && minDateTime < DateTime.UtcNow.AddMinutes(ApiRestrictions.FinancialGroupMinutesLimit))
			maxDateTime = DateTime.UtcNow.AddMinutes(ApiRestrictions.FinancialGroupMinutesLimit);

		filter.FinancialEventGroupStartedAfter = minDateTime.Value;
		filter.FinancialEventGroupStartedBefore = maxDateTime.Value;

		return filter;
	}

	/// <inheritdoc/>
	public FinancialEventGroupsFilter GetClosedFinancialEventGroupsFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncDateFrom, string currency)
	{
		FinancialEventGroupsFilter filter = GetFinancialEventGroupsFilter(minDateTime, maxDateTime, syncDateFrom, currency);
		filter.PeriodStatus = ProcessingStatus.Closed;

		return filter;
	}

	/// <inheritdoc/>
	public FinancialEventGroupsFilter GetAllFinancialEventGroupsFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncDateFrom, string currency)
	{
		FinancialEventGroupsFilter filter = GetFinancialEventGroupsFilter(minDateTime, maxDateTime, syncDateFrom, currency);
		filter.PeriodStatus = ProcessingStatus.Open | ProcessingStatus.Closed;

		return filter;
	}
}
