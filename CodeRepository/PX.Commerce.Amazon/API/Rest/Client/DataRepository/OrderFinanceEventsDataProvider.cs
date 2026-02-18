using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest
{
	public class OrderFinanceEventsDataProvider : RestDataProviderBase, IOrderFinanceEventsDataProvider
	{
		private IPeriodIterator PeriodIterator { get; set; }

		/// <summary>
		/// Initializes a new instance of the <see cref="OrderFinanceEventsDataProvider"/> class.
		/// </summary>
		/// <param name="restClient">The amazon rest client.</param>
		/// <param name="periodIterator">The period iterator.</param>
		public OrderFinanceEventsDataProvider(IAmazonRestClient restClient, IPeriodIterator periodIterator)
			: base(restClient)
		{
			PeriodIterator = periodIterator ?? throw new PXArgumentException(nameof(periodIterator), ErrorMessages.ArgumentNullException);
		}

		protected override string GetListUrl => "/finances/v0/financialEvents";

		protected override string GetSingleUrl => throw new NotImplementedException();

		private string FinancialEventsByOrderIdUrl = "/finances/v0/orders/{id}/financialEvents";

		/// <inheritdoc/>
		public async IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsByOrderAsync(FinancialEventsFilterByOrder filter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			if (filter is null)
				throw new PXArgumentException(nameof(filter), ErrorMessages.ArgumentNullException);

			if (string.IsNullOrWhiteSpace(filter.OrderId))
				throw new PXArgumentException(nameof(filter.OrderId), ErrorMessages.FieldIsEmpty, nameof(filter.OrderId));

			var urlSegments = MakeUrlSegments(filter.OrderId);

			await foreach (var item in base.GetAll<OrderFinancialEvents, GetOrderFinancialEventsResponse, OrderFinancialEventsPage>(urlSegments: urlSegments, url: this.FinancialEventsByOrderIdUrl, cancellationToken: cancellationToken))
			{
				cancellationToken.ThrowIfCancellationRequested();

				yield return item;
			}
		}

		/// <inheritdoc/>
		public async IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsWithReturnByOrderAsync(FinancialEventsFilterByOrder filter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			await foreach (var item in GetFinancialEventsByOrderAsync(filter, cancellationToken))
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (item.RefundEventList?.Any() == false)
					continue;

				yield return item;
			}

			yield break;
		}

		/// <inheritdoc/>
		public async IAsyncEnumerable<OrderFinancialEvents> GetFinancialEventsAsync(FinancialEventsFilter filter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			await foreach (var item in base.GetAll<OrderFinancialEvents, GetOrderFinancialEventsResponse, OrderFinancialEventsPage>(filter,url: this.GetListUrl, cancellationToken: cancellationToken))
			{
				cancellationToken.ThrowIfCancellationRequested();

				yield return item;
			}
		}
	}
}
