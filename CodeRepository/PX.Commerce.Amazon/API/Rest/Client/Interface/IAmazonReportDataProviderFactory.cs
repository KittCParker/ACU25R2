#nullable enable

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	public interface IReportDataProviderFactory
	{
		IAmazonReportDataProvider CreateInstance(IAmazonRestClient restClient, string reportType, string[] marketplaceIds);
	}
}
