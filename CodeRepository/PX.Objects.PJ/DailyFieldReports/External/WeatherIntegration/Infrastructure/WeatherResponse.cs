using System;
using System.Net;

namespace PX.Objects.PJ.DailyFieldReports.External.WeatherIntegration.Infrastructure
{
	public class WeatherResponse
	{
		public HttpStatusCode StatusCode { get; set; }

		public string Content { get; set; }

		public Uri ResponseUri { get; set; }
	}
}
