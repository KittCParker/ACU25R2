using PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Infrastructure;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Data;
using PX.CS.Contracts.Interfaces;
using System.Net.Http;
using System.Threading.Tasks;
using System.Threading;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Services
{
    public abstract class WeatherIntegrationBaseStrategy<TModel> : IWeatherIntegrationStrategy
        where TModel : class, new()
    {
        protected WeatherClient WeatherClient;

		protected IHttpClientFactory HttpClientFactory;

		protected abstract string BaseUrl { get; }

		public WeatherIntegrationBaseStrategy(IHttpClientFactory factory)
		{
			HttpClientFactory = factory;
		}

		public void InitializeRequest(PXGraph graph, WeatherIntegrationSetup weatherIntegrationSetup)
		{
			WeatherClient = new WeatherClient(graph, BaseUrl, HttpClientFactory, weatherIntegrationSetup.IsWeatherProcessingLogEnabled);
		}

		public async Task<DailyFieldReportWeather> GetDailyFieldReportWeatherAsync(CancellationToken cancellationToken)
        {
            var model = await WeatherClient.ExecuteAsync<TModel>(cancellationToken);
            return CreateDailyFieldReportWeather(model);
        }

		public async Task TestConnectionAsync(CancellationToken cancellationToken)
		{
			await WeatherClient.ExecuteAsync<TModel>(cancellationToken);
		}

		public abstract void AddRequiredParameters(WeatherIntegrationSetup weatherIntegrationSetup);

        public abstract void AddCityAndCountryParameters(IAddressLocation location);

        public abstract void AddZipCodeAndCountryParameters(IAddressLocation location);

        public abstract void AddGeographicLocationParameters(IAddressLocation location);

        protected abstract DailyFieldReportWeather CreateDailyFieldReportWeather(TModel model);
	}
}
