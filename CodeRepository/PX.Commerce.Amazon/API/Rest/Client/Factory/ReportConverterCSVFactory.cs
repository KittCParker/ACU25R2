#nullable enable
using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class ReportConverterCSVFactory : IAmazonReportConverterFactory
	{
		public IAmazonReportConverter CreateInstance() => new ReportConverterCSV();
	}
}
