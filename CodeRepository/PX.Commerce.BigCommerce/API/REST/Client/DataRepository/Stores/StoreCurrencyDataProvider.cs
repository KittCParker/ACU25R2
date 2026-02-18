using System.Collections.Generic;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class StoreCurrencyDataProviderFactory : IBCRestDataProviderFactory<IRestDataReader<List<Currency>>>
	{
		public virtual IRestDataReader<List<Currency>> CreateInstance(IBigCommerceRestClient restClient) => new StoreCurrencyDataProvider(restClient);
	}

	public class StoreCurrencyDataProvider : IRestDataReader<List<Currency>>
	{
		private readonly IBigCommerceRestClient _restClient;

		public StoreCurrencyDataProvider(IBigCommerceRestClient restClient)
		{
			_restClient = restClient;
		}

		public virtual async Task<List<Currency>> Get()
		{
			const string resourceUrl = "v2/currencies";
			var request = _restClient.MakeHttpRequest(resourceUrl);
			var store = await _restClient.Get<List<Currency>>(request);
			return store;
		}
	}
}
