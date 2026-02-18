using PX.Common;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Descriptor
{
    [PXLocalizable]
    public static class WeatherIntegrationMessages
    {
        public const string ToLoadWeatherConditionsMustBeSpecifiedForDailyFieldReport =
            "To load weather conditions {0} and {1} must be specified for the daily field report.";

		public const string ToLoadWeatherConditionsMustBeSpecifiedOnWeatherIntegrationSettingsTab =
			"To be able to load weather conditions, configure weather service integration on the Daily Field Reports tab of the Project Management Preferences (PJ101000) form first.";

        public const string WeatherApiServiceMustBeSelected = "Weather API Service must be selected.";
    }
}
