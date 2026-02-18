#nullable enable
using PX.Commerce.Amazon.API.Rest;
using System;

namespace PX.Commerce.Amazon.Sync.Interfaces;

/// <summary>
/// Defines an interface to get financial group filter.
/// </summary>
public interface IGetFinancialGroupFilter
{
	/// <summary>
	/// Provides a filter to obtain closed financial group data with the specified parameters.
	/// </summary>
	/// <param name="minDateTime">The start date the group to be filtered.</param>
	/// <param name="maxDateTime">The end date the group to be filtered.</param>
	/// <param name="syncDateFrom">The earliest date the configuration allows.</param>
	/// <param name="currency">The currency of the store.</param>
	/// <returns>The new instance of the <see cref="FinancialEventGroupsFilter"/> with initialized data.</returns>
	FinancialEventGroupsFilter GetClosedFinancialEventGroupsFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncDateFrom, string currency);

	/// <summary>
	/// Provides a filter to obtain all financial group data with the specified parameters.
	/// </summary>
	/// <param name="minDateTime">The start date the group to be filtered.</param>
	/// <param name="maxDateTime">The end date the group to be filtered.</param>
	/// <param name="syncDateFrom">The earliest date the configuration allows.</param>
	/// <param name="currency">The currency of the store.</param>
	/// <returns>The new instance of the <see cref="FinancialEventGroupsFilter"/> with initialized data.</returns>
	FinancialEventGroupsFilter GetAllFinancialEventGroupsFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncDateFrom, string currency);
}
