using System;
using System.Collections.Generic;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	/// <summary>
	/// Defines an interface to obtain non-order related financial data.
	/// </summary>
	public interface INonOrderFinanceEventsDataProvider
	{
		/// <summary>
		/// Retrieves financial events by the specified <paramref name="financialEventsFilterByGroup"/>.
		/// </summary>
		/// <param name="financialEventsFilterByGroup">The filter.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>An async sequence of non-order related financial events.</returns>
		IAsyncEnumerable<NonOrderFinancialEvents> GetFinancialEventsByGroupAsync(FinancialEventsFilterByGroup financialEventsFilterByGroup, CancellationToken cancellationToken);

		/// <summary>
		/// Retrieves financial events iteratively by the specified <paramref name="financialEventsFilterByGroup"/>.
		/// </summary>
		/// <param name="financialEventsFilterByGroup">The filter.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>An async sequence of non-order related financial events.</returns>
		IAsyncEnumerable<(NonOrderFinancialEvents Events, DateTime Date)> GetFinancialEventsIterativelyAsync(FinancialEventsFilterByGroup financialEventsFilterByGroup, CancellationToken cancellationToken);
	}
}
