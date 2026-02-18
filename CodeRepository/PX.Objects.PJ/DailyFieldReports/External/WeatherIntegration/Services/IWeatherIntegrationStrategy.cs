using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Data;
using PX.CS.Contracts.Interfaces;
using System.Threading.Tasks;
using System.Threading;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Services
{
    public interface IWeatherIntegrationStrategy
    {
		Task<DailyFieldReportWeather> GetDailyFieldReportWeatherAsync(CancellationToken cancellationToken);

		Task TestConnectionAsync(CancellationToken cancellationToken);

        void InitializeRequest(PXGraph graph, WeatherIntegrationSetup weatherIntegrationSetup);

        void AddRequiredParameters(WeatherIntegrationSetup weatherIntegrationSetup);

        void AddCityAndCountryParameters(IAddressLocation location);

        void AddZipCodeAndCountryParameters(IAddressLocation location);

        void AddGeographicLocationParameters(IAddressLocation location);
	}
}
