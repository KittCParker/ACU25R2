using System.Collections.Generic;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class StoreStatesProviderFactory : IBCRestDataProviderFactory<IRestDataReader<List<States>>>
	{
		public virtual IRestDataReader<List<States>> CreateInstance(IBigCommerceRestClient restClient) => new StoreStatesProvider(restClient);
	}

	public class StoreStatesProvider : IRestDataReader<List<States>>
	{
		private readonly IBigCommerceRestClient _restClient;

		public StoreStatesProvider(IBigCommerceRestClient restClient)
		{
			_restClient = restClient;
		}


		public virtual async Task<List<States>> Get()
		{
			const string resourceUrl = "v2/countries/states";

			var filter = new Filter();
			var needGet = true;

			filter.Page = 1;
			filter.Limit = 250;

			List<States> States = new List<States>();
			while (needGet)
			{
				Dictionary<string, string> queryParameters = null;
				if (filter != null)
					queryParameters = filter?.AddFilter();
				var request = _restClient.MakeHttpRequest(resourceUrl, queryParameters);
				var state = await _restClient.Get<List<States>>(request);
				States.AddRange(state);
				if (state.Count < 250) needGet = false;
				filter.Page++;
			}

			return States;
		}
	}
}
