using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;

namespace PX.Objects.PJ.DailyFieldReports.PJ.DAC
{
    [PXCacheName("Weather Processing Log")]
    public class WeatherProcessingLog : BaseCache, IBqlTable
    {
        [PXDBIdentity(IsKey = true)]
        public int? WeatherProcessingLogId
        {
            get;
            set;
        }

        [PXBool]
        public bool? Selected
        {
            get;
            set;
        }

        [PXDBInt]
        [PXDefault(typeof(DailyFieldReport.dailyFieldReportId.FromCurrent))]
        public int? DailyFieldReportId
        {
            get;
            set;
        }

        [PXDBString(20, IsUnicode = true)]
        [PXDefault(typeof(WeatherIntegrationSetup.weatherApiService.FromCurrent))]
        [PXUIField(DisplayName = "Weather Service", Required = false)]
        public string WeatherService
        {
            get;
            set;
        }

        [PXDBDate(PreserveTime = true)]
        [PXUIField(DisplayName = "Request Time")]
        public DateTime? RequestTime
        {
            get;
            set;
        }

        [PXDBString(IsUnicode = true)]
        [PXUIField(DisplayName = "Request Body")]
        public string RequestBody
        {
            get;
            set;
        }

        [PXDBImage]
        [PXUIField(DisplayName = "Request Status Icon")]
        public string RequestStatusIcon
        {
            get;
            set;
        }

        [PXDBDate(PreserveTime = true)]
        [PXUIField(DisplayName = "Response Time")]
        public DateTime? ResponseTime
        {
            get;
            set;
        }

        [PXDBString(IsUnicode = true)]
        [PXUIField(DisplayName = "Response Body")]
        public string ResponseBody
        {
            get;
            set;
        }

        public abstract class weatherProcessingLogId : BqlInt.Field<weatherProcessingLogId>
        {
        }

        public abstract class selected : BqlBool.Field<selected>
        {
        }

        public abstract class dailyFieldReportId : BqlInt.Field<dailyFieldReportId>
        {
        }

        public abstract class weatherService : BqlString.Field<weatherService>
        {
        }

        public abstract class requestTime : BqlDateTime.Field<requestTime>
        {
        }

        public abstract class requestBody : BqlString.Field<requestBody>
        {
        }

        public abstract class requestStatusIcon : BqlString.Field<requestStatusIcon>
        {
        }

        public abstract class responseTime : BqlDateTime.Field<responseTime>
        {
        }

        public abstract class responseBody : BqlString.Field<responseBody>
        {
        }

		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }

		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	}
}
