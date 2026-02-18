using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class OrderDataProviderFactory: IOrderDataProviderFactory
	{
		public IOrderDataProvider CreateInstance(IAmazonRestClient restClient) => new OrderDataProvider(restClient);
	}
}
