using System;
using System.Linq;
using System.Net.Http;
using PX.CS.Contracts.Interfaces;
using PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Descriptor;
using PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Models.WeatherBitModels;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Services
{
    public class WeatherBitIntegrationStrategy : WeatherIntegrationBaseStrategy<WeatherBitResponse>
    {
        private const string IconUrl = "https://www.weatherbit.io/static/img/icons/{0}.png";

        protected override string BaseUrl => "https://api.weatherbit.io/v2.0/current";

		public WeatherBitIntegrationStrategy(IHttpClientFactory factory) : base(factory) { }

		public override void AddRequiredParameters(WeatherIntegrationSetup weatherIntegrationSetup)
        {
			WeatherClient.AddQueryParameter("key", weatherIntegrationSetup.WeatherApiKey);
			WeatherClient.AddQueryParameter("units", WeatherIntegrationConstants.UnitOfMeasures.WeatherBitFahrenheit);
        }

        public override void AddCityAndCountryParameters(IAddressLocation location)
        {
			WeatherClient.AddQueryParameter("city", location.City);
			WeatherClient.AddQueryParameter("country", location.CountryID);
        }

        public override void AddZipCodeAndCountryParameters(IAddressLocation location)
        {
			WeatherClient.AddQueryParameter("postal_code", location.PostalCode);
			WeatherClient.AddQueryParameter("country", location.CountryID);
        }

        public override void AddGeographicLocationParameters(IAddressLocation location)
        {
			WeatherClient.AddQueryParameter("lat", location.Latitude);
			WeatherClient.AddQueryParameter("lon", location.Longitude);
        }

        protected override DailyFieldReportWeather CreateDailyFieldReportWeather(WeatherBitResponse model)
        {
            var response = model.Data.First();
            return new DailyFieldReportWeather
            {
                Icon = string.Format(IconUrl, response.Weather.Icon),
                TimeObserved = DateTimeOffset.FromUnixTimeSeconds(response.TimeObserved).ToUniversalTime().DateTime,
                TemperatureLevel = response.TemperatureLevel,
                WindSpeed = response.WindSpeed,
                Cloudiness = response.Cloudiness,
                Humidity = response.Humidity ?? decimal.Zero,
                PrecipitationAmount = GetPrecipitationAmount(response),
                LocationCondition = response.Weather.SiteCondition
            };
        }

        private static decimal? GetPrecipitationAmount(Models.WeatherBitModels.Data response)
        {
            if (response.Rain == decimal.Zero && response.Snowfall != decimal.Zero)
            {
                return response.Snowfall;
            }
            if (response.Rain != decimal.Zero && response.Snowfall == decimal.Zero)
            {
                return response.Rain;
            }
            return response.Weather.Code
                .StartsWith(WeatherIntegrationConstants.WeatherBitServiceWeatherCodes.StartCodeOfSnowRange)
                ? response.Snowfall
                : response.Rain;
        }
    }
}
