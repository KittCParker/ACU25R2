using System;
using System.Collections;
using System.Collections.Generic;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Extensions;

namespace PX.Objects.PJ.DailyFieldReports.PJ.Graphs
{
    public class ClearWeatherProcessingLogProcess : PXGraph<ClearWeatherProcessingLogProcess>
    {
        public PXSetup<WeatherIntegrationSetup> WeatherIntegrationSetup;

        [PXFilterable]
        public PXProcessingJoin<WeatherProcessingLog,
                InnerJoin<DailyFieldReport,
                    On<WeatherProcessingLog.dailyFieldReportId.IsEqual<DailyFieldReport.dailyFieldReportId>>>>
            WeatherProcessingLogs;

        public IEnumerable weatherProcessingLogs()
        {
            var logsLifeTime = GetLogsLifeTime();
            return SelectFrom<WeatherProcessingLog>
                .InnerJoin<DailyFieldReport>
                    .On<WeatherProcessingLog.dailyFieldReportId.IsEqual<DailyFieldReport.dailyFieldReportId>>
                .Where<WeatherProcessingLog.requestTime.IsLess<P.AsDateTime>>.View.Select(this, logsLifeTime);
        }

        public virtual void _(Events.RowSelected<WeatherProcessingLog> args)
        {
            WeatherProcessingLogs.SetProcessDelegate(ClearWeatherProcessingLog);
        }

        private DateTime? GetLogsLifeTime()
        {
            var days = WeatherIntegrationSetup.Current.WeatherProcessingLogTerm.GetValueOrDefault();
            var term = new TimeSpan(days - 1, 0, 0, 0);
            return Accessinfo.BusinessDate?.Subtract(term);
        }

        private static void ClearWeatherProcessingLog(List<WeatherProcessingLog> weatherProcessingLogs)
        {
            var graph = CreateInstance(typeof(PXGraph));
            graph.Caches<WeatherProcessingLog>().DeleteAll(weatherProcessingLogs);
            graph.Caches<WeatherProcessingLog>().Persist(PXDBOperation.Delete);
            throw new PXRefreshException();
        }
    }
}
