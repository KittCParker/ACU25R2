#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Defines an interface to get financial events data for a financial group from Amazon.
/// </summary>
public interface IFinanceGroupDataProvider
{
	/// <summary>
	/// Gets the financial events filtered by the <paramref name="financialEventGroupsFilter"/>.
	/// </summary>
	/// <param name="financialEventGroupsFilter">The filter for financial groups.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>An async sequence of the financial groups.</returns>
	IAsyncEnumerable<FinancialEventGroup> GetFinancialGroupsAsync(FinancialEventGroupsFilter financialEventGroupsFilter, CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the financial events filtered by the <paramref name="filter"/>.
	/// </summary>
	/// <param name="filter">The filter.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>An async sequence of the financial events.</returns>
	IAsyncEnumerable<FinancialGroupEvents> GetFinancialEventsByGroupAsync(FinancialEventsFilterByGroup filter, CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the financial events iteratively for the specified <paramref name="financialEventsFilterByGroup"/>.
	/// </summary>
	/// <param name="financialEventsFilterByGroup">The financial group filter for financial events.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>An async sequence of the financial events.</returns>
	IAsyncEnumerable<(FinancialGroupEvents Events, DateTime Date)> GetFinancialEventsIterativelyAsync(FinancialEventsFilterByGroup financialEventsFilterByGroup, CancellationToken cancellationToken = default);
}
