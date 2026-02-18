using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class ReportRunner<TOut> : IReportRunner<TOut>
		where TOut : IExternEntity, new()
	{
		private const int WAIT_DELAY = 5000;
		private const int DueTime = 1800000;//The amount of time to delay before callback is invoked, in milliseconds.
		private const int PeriodTime = 1800000; //clean the cached reportId by 30 minutes
		private static ConcurrentDictionary<string, string> CachedReportRequestRecords = new();
		private static ConcurrentDictionary<DateTime, string> CachedReportRecordsTimeList = new();
		private static Timer RestoreTimer = new Timer(_ => ReleaseCachedData(), null, DueTime, PeriodTime);
		IAmazonReportDataProvider _dataProvider;
		IAmazonReportConverter _reportConverter;
		IAmazonReportReader _reportReader;

		public ReportRunner(IAmazonReportDataProvider dataProvider, IAmazonReportConverter reportConverter, IAmazonReportReader reportReader)
		{
			_dataProvider = dataProvider;
			_reportConverter = reportConverter;
			_reportReader = reportReader;
		}

		/// <inheritdoc/>
		public async Task<IEnumerable<TOut>> GetRecordsFromReport(CancellationToken cancellationToken = default)
		{
			return await GetRecordsFromReport(new(), null, false, cancellationToken);
		}

		/// <inheritdoc/>
		public async Task<IEnumerable<TOut>> GetRecordsFromReport(CreateReportSpecification reportFilter, int? maxPeriodDays = null, bool cachedReportID = true, CancellationToken cancellationToken = default)
		{
			IEnumerable<CreateReportSpecification> splitedFilters = SplitReportPeriods(reportFilter, maxPeriodDays);

			IEnumerable<TOut> resultData = Enumerable.Empty<TOut>();

			var allResult = await Task.WhenAll(splitedFilters.Select(eachFilter => GetRecordsFromSingleReport(eachFilter, cachedReportID, cancellationToken)));
			allResult.ForEach(result => resultData = resultData.Concat(result));

			return resultData;
		}

		private async Task<IEnumerable<TOut>> GetRecordsFromSingleReport(CreateReportSpecification reportFilter, bool cachedReportID = true, CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();
			ReportDocument report = await GetReport(reportFilter, cachedReportID);
			byte[] byteReport = await _reportReader.ReadAsync(report.URL, report.CompressionAlgorithm);
			return _reportConverter.ConverFromBytesTo<TOut>(byteReport);
		}

		/// <summary>
		/// Some report APIs have the period limitation,
		/// Split the report periods based on the maxPeriodDays value
		/// </summary>
		private IEnumerable<CreateReportSpecification> SplitReportPeriods(CreateReportSpecification reportFilter, int? maxPeriodDays)
		{
			List<CreateReportSpecification> splitedFilters = new();

			if (!maxPeriodDays.HasValue || reportFilter?.DataStartTime.HasValue != true || reportFilter?.DataEndTime.HasValue != true
				|| reportFilter.DataStartTime.Value.AddDays(maxPeriodDays.Value) >= reportFilter.DataEndTime.Value)
			{
				splitedFilters.Add(reportFilter);
			}
			else
			{
				DateTime minDate = reportFilter.DataStartTime.Value;
				DateTime maxDate = reportFilter.DataEndTime.Value;
				while (true)
				{
					DateTime splitDate = minDate.AddDays(maxPeriodDays.Value);
					CreateReportSpecification filter = new()
					{
						DataStartTime = minDate,
						DataEndTime = maxDate,
						reportType = reportFilter.reportType,
						MarketplaceIds = reportFilter.MarketplaceIds,
						ReportOptions = reportFilter.ReportOptions,
					};
					splitedFilters.Add(filter);

					if (splitDate >= maxDate)
						break;

					filter.DataEndTime = splitDate;
					minDate = splitDate;
				}
			}

			return splitedFilters;
		}

		private async Task<ReportDocument> GetReport(CreateReportSpecification reportFilter, bool cachedReportID = false)
		{
			string reportDocumentId = string.Empty;
			reportFilter = _dataProvider.ValidateReportFilter(reportFilter);
			string uniqueFilterStr = reportFilter.ToUniqueFilterString();

			if (cachedReportID && CachedReportRequestRecords.ContainsKey(uniqueFilterStr))
			{
				reportDocumentId = CachedReportRequestRecords[uniqueFilterStr];
			}

			if(string.IsNullOrEmpty(reportDocumentId))
			{
				CreateReportResponse reportResponse = await _dataProvider.RequestReport(reportFilter);
				ReportVerificationDocument verificationResult = await VerifyReport(reportResponse.ReportId);

				if(verificationResult == null || string.IsNullOrEmpty(verificationResult.ReportDocumentId))
				{
					throw new PXException(AmazonMessages.ReportGenerationError, verificationResult?.ProcessingStatus);
				}

				reportDocumentId = verificationResult.ReportDocumentId;
				if (cachedReportID && verificationResult.ProcessingStatus == FeedProcessingStatus.Done)
				{
					CachedReportRequestRecords[uniqueFilterStr] = reportDocumentId;
					CachedReportRecordsTimeList[DateTime.Now] = uniqueFilterStr;
				}
			}
			
			//we can only get the report with ProcessingStatus "DONE" and it has the reportDocumentId;
			return await _dataProvider.RetrieveReport(reportDocumentId);
		}

		private async Task<ReportVerificationDocument> VerifyReport(string reportId)
		{
			ReportVerificationDocument result = await _dataProvider.GetReportProcessingStatus(reportId);

			while (result.ProcessingStatus.IsIn(FeedProcessingStatus.InProgress, FeedProcessingStatus.InQueue))
			{
				Thread.Sleep(WAIT_DELAY);
				result = await _dataProvider.GetReportProcessingStatus(reportId);
			}

			return result;
		}

		private static void ReleaseCachedData()
		{
			if (!CachedReportRecordsTimeList.Any())
			{
				CachedReportRequestRecords.Clear();
				return;
			}

			var expiredRecords = CachedReportRecordsTimeList.Where(timeRecord => timeRecord.Key.AddMinutes(40) < DateTime.Now);
			//Clean the expired cached report document info
			CachedReportRequestRecords.RemoveRange(expiredRecords.Select(timeRecord => timeRecord.Value));
			//Clean the expired time records for the deleted report request
			CachedReportRecordsTimeList.RemoveRange(expiredRecords.Select(timeRecord => timeRecord.Key));
		}
	}
}
