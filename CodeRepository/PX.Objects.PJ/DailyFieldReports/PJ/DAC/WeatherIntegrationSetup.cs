using PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using System;
using PX.Objects.CS;

namespace PX.Objects.PJ.DailyFieldReports.PJ.DAC
{
    [PXCacheName("Project Management Preferences - Weather Service Integration Settings")]
    [PXPrimaryGraph(typeof(ProjectManagementSetupMaint))]
	public class WeatherIntegrationSetup : BaseCache, IBqlTable
    {
        [PXDBString(20, IsUnicode = true)]
        [PXUIField(DisplayName = "Weather API Service", FieldClass = nameof(FeaturesSet.WeatherServices))]
        [WeatherApiService.List]
        public string WeatherApiService
        {
            get;
            set;
        }

        [PXRSACryptString(255)]
        [PXUIField(DisplayName = "Weather API Key", FieldClass = nameof(FeaturesSet.WeatherServices))]
        public string WeatherApiKey
        {
            get;
            set;
        }

        [PXDBString(25, IsUnicode = true)]
        [PXUIField(DisplayName = "Request By", FieldClass = nameof(FeaturesSet.WeatherServices))]
        [WeatherRequestParameters.List]
        [PXUIEnabled(typeof(weatherApiService.IsNotNull))]
        public string RequestParametersType
        {
            get;
            set;
        }

        [PXDBString(20, IsUnicode = true)]
        [PXUIField(DisplayName = "UOM Format", FieldClass = nameof(FeaturesSet.WeatherServices))]
        [PXDefault(Descriptor.Attributes.UnitOfMeasureFormat.Imperial)]
        [UnitOfMeasureFormat.List]
        public string UnitOfMeasureFormat
        {
            get;
            set;
        }

        [PXDBBool]
        [PXUIField(DisplayName = "Enable Weather Processing Log", FieldClass = nameof(FeaturesSet.WeatherServices))]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        public bool? IsWeatherProcessingLogEnabled
        {
            get;
            set;
        }

        [PXDBInt(MinValue = 1)]
        [PXUIField(DisplayName = "Weather Processing Log Term (Days)", FieldClass = nameof(FeaturesSet.WeatherServices))]
        [PXUIEnabled(typeof(isWeatherProcessingLogEnabled.IsEqual<True>))]
        public int? WeatherProcessingLogTerm
        {
            get;
            set;
        }

        public abstract class weatherApiService : BqlString.Field<weatherApiService>
        {
        }

        public abstract class weatherApiKey : BqlString.Field<weatherApiKey>
        {
        }

        public abstract class requestParametersType : BqlString.Field<requestParametersType>
        {
        }

        public abstract class unitOfMeasureFormat : BqlString.Field<unitOfMeasureFormat>
        {
        }

        public abstract class isWeatherProcessingLogEnabled : BqlBool.Field<isWeatherProcessingLogEnabled>
        {
        }

        public abstract class weatherProcessingLogTerm : BqlInt.Field<weatherProcessingLogTerm>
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
