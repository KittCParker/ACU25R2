using System;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
    public class StoreRestDataProvider :  IRestDataReader<Store>
    {
        private readonly IBigCommerceRestClient _restClient;
        
        public StoreRestDataProvider(IBigCommerceRestClient restClient)
        {
            _restClient = restClient;
		}

		public virtual async Task<Store> Get()
        {
            const string resourceUrl = "v2/store";
            var request = _restClient.MakeHttpRequest(resourceUrl);
            var store = await _restClient.Get<Store>(request);
            return store;
        }       
    }
}
