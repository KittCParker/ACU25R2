using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest
{
	public class NonOrderFinanceEventsDataProvider : RestDataProviderBase, INonOrderFinanceEventsDataProvider
	{
		private IPeriodIterator PeriodIterator { get; set; }

		/// <summary>
		/// Initializes a new instance of the <see cref="NonOrderFinanceEventsDataProvider"/> class.
		/// </summary>
		/// <param name="restClient">The amazon rest client.</param>
		/// <param name="periodIterator">The period iterator.</param>
		public NonOrderFinanceEventsDataProvider(IAmazonRestClient restClient, IPeriodIterator periodIterator)
			: base(restClient)
		{
			PeriodIterator = periodIterator ?? throw new PXArgumentException(nameof(periodIterator), ErrorMessages.ArgumentNullException);
		}

		protected override string GetListUrl => "/finances/v0/financialEvents";

		protected override string GetSingleUrl => throw new NotImplementedException();

		private string FinancialEventsByGroupIdUrl = "/finances/v0/financialEventGroups/{id}/financialEvents";

		/// <inheritdoc/>
		public async IAsyncEnumerable<NonOrderFinancialEvents> GetFinancialEventsByGroupAsync(FinancialEventsFilterByGroup filter, [EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			if (filter is null)
				throw new PXArgumentException(nameof(filter), ErrorMessages.ArgumentNullException);

			if (string.IsNullOrWhiteSpace(filter.FinancialEventGroupId))
				throw new PXArgumentException(nameof(filter.FinancialEventGroupId), ErrorMessages.FieldIsEmpty, nameof(filter.FinancialEventGroupId));

			var urlSegments = MakeUrlSegments(filter.FinancialEventGroupId);

			await foreach (var item in base.GetAll<NonOrderFinancialEvents, GetNonOrderFinancialEventsResponse, NonOrderFinancialEventsPage>(filter, urlSegments, this.FinancialEventsByGroupIdUrl))
			{
				cancellationToken.ThrowIfCancellationRequested();

				yield return item;
			}
		}

		/// <inheritdoc/>
		public async IAsyncEnumerable<(NonOrderFinancialEvents Events, DateTime Date)> GetFinancialEventsIterativelyAsync(FinancialEventsFilterByGroup financialEventsFilterByGroup, [EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			if (financialEventsFilterByGroup is null)
				throw new PXArgumentException(nameof(financialEventsFilterByGroup), ErrorMessages.ArgumentNullException);

			async IAsyncEnumerable<(NonOrderFinancialEvents Events, DateTime Date)> Fetch(Period period)
			{
				var filter = new FinancialEventsFilterByGroup
				{
					FinancialEventGroupId = financialEventsFilterByGroup.FinancialEventGroupId,
					PostedAfter = period.Start,
					PostedBefore = period.End
				};

				await foreach (NonOrderFinancialEvents financialEvents in this.GetFinancialEventsByGroupAsync(filter, cancellationToken))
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

				await foreach ((NonOrderFinancialEvents, DateTime) item in financialEventsPerDate)
				{
					yield return item;
				}
			}
		}
	}
}
