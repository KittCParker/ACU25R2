using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Services
{
    public interface IWeatherIntegrationService
    {
        Task<DailyFieldReportWeather> GetDailyFieldReportWeatherAsync(CancellationToken cancellationToken);
		Task TestConnectionAsync(CancellationToken cancellationToken);
    }
}
