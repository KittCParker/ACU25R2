#nullable enable
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface;

/// <summary>
/// Defines an interface for the report runner functionality.
/// </summary>
/// <typeparam name="TOut"></typeparam>
public interface IReportRunner<TOut>
		where TOut : IExternEntity, new()
{
	/// <summary>
	/// Gets the records from the report.
	/// </summary>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>The collection of records.</returns>
	Task<IEnumerable<TOut>> GetRecordsFromReport(CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the records from the report for the specified <paramref name="reportFilter"/>.
	/// </summary>
	/// <param name="reportFilter">The report filter.</param>
	/// <param name="maxPeriodDays">The maximum days to include into the report.</param>
	/// <param name="cachedReportID">The cached report id.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>The collection of records.</returns>
	Task<IEnumerable<TOut>> GetRecordsFromReport(CreateReportSpecification reportFilter, int? maxPeriodDays = null, bool cachedReportID = true, CancellationToken cancellationToken = default);
}
