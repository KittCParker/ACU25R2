using System.Collections.Generic;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	/// <summary>
	/// Defines an interface to get financial events data from Amazon.
	/// </summary>
	public interface IOrderFinanceEventsDataProvider
	{
		/// <summary>
		/// Gets the financial events filtered by the <paramref name="filter"/>.
		/// </summary>
		/// <param name="filter">The financial events filter.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>An async sequence of financial events.</returns>
		IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsByOrderAsync(FinancialEventsFilterByOrder filter, CancellationToken cancellationToken);

		/// <summary>
		/// Gets the financial events filtered by the <paramref name="filter"/>.
		/// </summary>
		/// <param name="filter">The financial events filter.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>An async sequence of financial events.</returns>
		IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsAsync(FinancialEventsFilter filter, CancellationToken cancellationToken);

		/// <summary>
		/// Gets the financial events with return that belong to the order specified in the <paramref name="filter"/>.
		/// </summary>
		/// <param name="filter">The order filter.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>An async sequence of financial events with return.</returns>
		IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsWithReturnByOrderAsync(FinancialEventsFilterByOrder filter, CancellationToken cancellationToken);
	}
}
