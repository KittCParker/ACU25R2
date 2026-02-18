using PX.Commerce.Amazon.API;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Data;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.Sync.Utility
{
	public class NonOrderFeeGroupHandler : INonOrderFeeGroupHandler
	{
		private readonly INonOrderFinanceEventsDataProvider _financeEventsDataProvider;
		private readonly IFinanceGroupDataProvider _financeGroupDataProvider;
		private readonly IStatementPeriodParser _statementPeriodParser;
		private readonly IGetFinancialGroupFilter _financialGroupFilterProvider;

		/// <summary>
		/// Initializes a new instance of the <see cref="NonOrderFeeGroupHandler"/> class.
		/// </summary>
		/// <param name="financeEventsDataProvider">The non-ordr related finance events data provider.</param>
		/// <param name="financeGroupDataProvider">The finance group data provider.</param>
		/// <param name="statementPeriodParser">The statement period parser.</param>
		/// <param name="financialGroupFilterProvider">The financial group filter profvider.</param>
		public NonOrderFeeGroupHandler(INonOrderFinanceEventsDataProvider financeEventsDataProvider,
			IFinanceGroupDataProvider financeGroupDataProvider,
			IStatementPeriodParser statementPeriodParser,
			IGetFinancialGroupFilter financialGroupFilterProvider)
		{
			_financeEventsDataProvider = financeEventsDataProvider;
			_financeGroupDataProvider = financeGroupDataProvider;
			_statementPeriodParser = statementPeriodParser;
			_financialGroupFilterProvider = financialGroupFilterProvider;
		}

		private async Task<FinancialEventGroup> GetFinancialGroupByPeriodAsync(string statementPeriod, FinancialEventGroupsFilter filter, CancellationToken cancellationToken)
		{
			await Task.Yield();

			await foreach (FinancialEventGroup financialGroup in _financeGroupDataProvider.GetFinancialGroupsAsync(filter, cancellationToken))
			{
				if (_statementPeriodParser.PrepareStatementPeriod(financialGroup.FinancialEventGroupStart, financialGroup.FinancialEventGroupEnd) == statementPeriod)
					return financialGroup;
			}

			throw new PXException(AmazonMessages.FinancialGroupStetementPeriodIsMissing);
		}

		public async Task<NonOrderFeeGroup> PrepareNonOrderFeeGroupAsync(string statementPeriod, string storeCurrency, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(statementPeriod))
				throw new PXArgumentException(nameof(statementPeriod), ErrorMessages.ArgumentNullException);

			if (string.IsNullOrWhiteSpace(storeCurrency))
				throw new PXArgumentException(nameof(storeCurrency), ErrorMessages.ArgumentNullException);

			(DateTime startsFrom, DateTime endsWith) = _statementPeriodParser.ParseDatePeriod(statementPeriod);

			//
			// Sometimes it happens that the financial event posted date does not match the financial group period it belongs to.
			// For example, the group is within '2024-05-31T22:14:54Z' and '2024-06-14T22:14:54Z' however, there is one event from '2024-06-14T22:15:01Z'. It was posted 5 seconds later the financial group was closed.
			// Therefore to cover such weird cases we have to add an offset to load more data.
			// It should not affect the performance because the main filter by group id is applied.
			//
			startsFrom = startsFrom.AddDays(-1);
			endsWith = endsWith.AddDays(1);
			FinancialEventGroupsFilter filter = _financialGroupFilterProvider.GetClosedFinancialEventGroupsFilter(startsFrom, endsWith, null, storeCurrency);
			FinancialEventGroup financialEventGroup = await this.GetFinancialGroupByPeriodAsync(statementPeriod, filter, cancellationToken);

			if (financialEventGroup.ProcessingStatus == ProcessingStatus.Closed
				&& (!financialEventGroup.FinancialEventGroupEnd.HasValue || !financialEventGroup.FinancialEventGroupStart.HasValue))
			{
				throw new PXException(AmazonMessages.NonOrderFeeDescriptionIsIncorrect);
			}

			NonOrderFeeGroup nonOrderFeeGroup = new NonOrderFeeGroup { FinancialEventGroup = financialEventGroup };
			var filterByGroup = new FinancialEventsFilterByGroup
			{
				PostedAfter = startsFrom,
				PostedBefore = endsWith,
				FinancialEventGroupId = financialEventGroup.FinancialEventGroupId
			};

			await Task.Yield();
			await foreach (var eventsByDay in _financeEventsDataProvider.GetFinancialEventsIterativelyAsync(filterByGroup, cancellationToken))
				nonOrderFeeGroup.FinancialEventsByDate.Add(eventsByDay);

			return nonOrderFeeGroup;
		}
	}
}
