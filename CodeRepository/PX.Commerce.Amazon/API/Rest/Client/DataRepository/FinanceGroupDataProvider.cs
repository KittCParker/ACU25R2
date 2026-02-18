#nullable enable
using PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Provides a functionality to load data related to Amazon financial groups.
/// </summary>
public class FinanceGroupDataProvider : RestDataProviderBase, IFinanceGroupDataProvider
{
	private const string FinancialEventGroupsUrl = "/finances/v0/financialEventGroups";

	private const string FinancialEventsByGroupIdUrl = "/finances/v0/financialEventGroups/{id}/financialEvents";

	private IPeriodIterator PeriodIterator { get; set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="FinanceGroupDataProvider"/> class.
	/// </summary>
	/// <param name="restClient">The amazon rest client.</param>
	/// <param name="periodIterator">The period iterator.</param>
	public FinanceGroupDataProvider(IAmazonRestClient restClient, IPeriodIterator periodIterator)
		: base(restClient)
	{
		PeriodIterator = periodIterator ?? throw new PXArgumentException(nameof(periodIterator), ErrorMessages.ArgumentNullException);
	}

	/// <inheritdoc/>
	protected override string GetListUrl => "/finances/v0/financialEvents";

	/// <inheritdoc/>
	protected override string GetSingleUrl => throw new NotImplementedException();

	/// <inheritdoc/>
	public async IAsyncEnumerable<FinancialEventGroup> GetFinancialGroupsAsync(FinancialEventGroupsFilter financialEventGroupsFilter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
	{
		if (financialEventGroupsFilter is null)
			throw new PXArgumentException(nameof(financialEventGroupsFilter), ErrorMessages.ArgumentNullException);

		await foreach (FinancialEventGroup financialGroup in base.GetAll<FinancialEventGroup, GetFinancialEventGroupsResponse, FinancialEventGroupList>(financialEventGroupsFilter, url: FinancialEventGroupsUrl))
		{
			cancellationToken.ThrowIfCancellationRequested();

			if (financialGroup.BeginningBalance != null && financialGroup.BeginningBalance.CurrencyCode != financialEventGroupsFilter.StoreCurrency)
				continue;

			if (financialGroup.OriginalTotal != null && financialGroup.OriginalTotal.CurrencyCode != financialEventGroupsFilter.StoreCurrency)
				continue;

			if (!financialGroup.FinancialEventGroupStart.HasValue)
				continue;

			if ((financialEventGroupsFilter.PeriodStatus & financialGroup.ProcessingStatus) != financialGroup.ProcessingStatus)
				continue;

			yield return financialGroup;
		}
	}

	/// <inheritdoc/>
	public async IAsyncEnumerable<FinancialGroupEvents> GetFinancialEventsByGroupAsync(FinancialEventsFilterByGroup filter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
	{
		if (filter is null)
			throw new PXArgumentException(nameof(filter), ErrorMessages.ArgumentNullException);

		if (string.IsNullOrWhiteSpace(filter.FinancialEventGroupId))
			throw new PXArgumentException(nameof(filter.FinancialEventGroupId), ErrorMessages.FieldIsEmpty, nameof(filter.FinancialEventGroupId));

		var urlSegments = MakeUrlSegments(filter.FinancialEventGroupId);

		await foreach (var item in base.GetAll<FinancialGroupEvents, GetFinancialGroupEventsResponse, FinancialGroupEventsPage>(filter, urlSegments, FinancialEventsByGroupIdUrl))
		{
			cancellationToken.ThrowIfCancellationRequested();

			yield return item;
		}
	}

	/// <inheritdoc/>
	public async IAsyncEnumerable<(FinancialGroupEvents Events, DateTime Date)> GetFinancialEventsIterativelyAsync(FinancialEventsFilterByGroup financialEventsFilterByGroup, [EnumeratorCancellation] CancellationToken cancellationToken = default)
	{
		if (financialEventsFilterByGroup is null)
			throw new PXArgumentException(nameof(financialEventsFilterByGroup), ErrorMessages.ArgumentNullException);

		async IAsyncEnumerable<(FinancialGroupEvents Events, DateTime Date)> Fetch(Period period)
		{
			var filter = new FinancialEventsFilterByGroup
			{
				FinancialEventGroupId = financialEventsFilterByGroup.FinancialEventGroupId,
				PostedAfter = period.Start,
				PostedBefore = period.End
			};

			await foreach (FinancialGroupEvents financialEvents in this.GetFinancialEventsByGroupAsync(filter, cancellationToken))
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (!financialEvents.IsValid)
					continue;

				yield return (financialEvents, period.Start.ToLocalTime());
			}
		}

		Period periodToIterate = new(financialEventsFilterByGroup.PostedAfter!.Value, financialEventsFilterByGroup.PostedBefore!.Value);

		foreach (var financialEventsPerDate in PeriodIterator.IterateLogicWithinPeriodByInterval(periodToIterate, Fetch))
		{
			cancellationToken.ThrowIfCancellationRequested();

			await foreach ((FinancialGroupEvents, DateTime) item in financialEventsPerDate)
			{
				yield return item;
			}
		}
	}
}
