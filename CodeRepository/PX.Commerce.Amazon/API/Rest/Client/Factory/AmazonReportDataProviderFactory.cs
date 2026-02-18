#nullable enable
using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class ReportDataProviderFactory : IReportDataProviderFactory
	{
		public IAmazonReportDataProvider CreateInstance(IAmazonRestClient restClient, string reportType, string[] marketplaceIds)
			=> new ReportDataProvider(restClient, reportType, marketplaceIds);
	}
}
