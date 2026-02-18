using System.Collections.Generic;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class StoreCountriesProviderFactory : IBCRestDataProviderFactory<IRestDataReader<List<Countries>>>
	{
		public virtual IRestDataReader<List<Countries>> CreateInstance(IBigCommerceRestClient restClient) => new StoreCountriesProvider(restClient);
	}

	public class StoreCountriesProvider : IRestDataReader<List<Countries>>
    {
        private readonly IBigCommerceRestClient _restClient;

        public StoreCountriesProvider(IBigCommerceRestClient restClient)
        {
            _restClient = restClient;
        }

		public virtual async Task<List<Countries>> Get()
        {
            const string resourceUrl = "v2/countries";
          
			var filter =  new Filter();
			var needGet = true;

			filter.Page = 1;
			filter.Limit = 250;
			
			List<Countries> Countries = new List<Countries>();
			while (needGet)
			{
				Dictionary<string, string> queryParameters = null;
				if (filter != null)
					queryParameters = filter?.AddFilter();
				var request = _restClient.MakeHttpRequest(resourceUrl, queryParameters);
				var country = await _restClient.Get<List<Countries>>(request);
				Countries.AddRange(country);
				if(country.Count<250) needGet = false;
				filter.Page++;
			}
			
            return Countries;
        }
	}
}
