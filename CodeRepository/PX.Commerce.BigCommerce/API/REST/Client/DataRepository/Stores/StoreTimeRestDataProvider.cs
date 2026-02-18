using System;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
    public class StoreTimeRestDataProvider :  IRestDataReader<StoreTime>
    {
        private readonly IBigCommerceRestClient _restClient;
        
        public StoreTimeRestDataProvider(IBigCommerceRestClient restClient)
        {
            _restClient = restClient;
		}

		public virtual async Task<StoreTime> Get()
        {
            const string resourceUrl = "v2/time";

            var request = _restClient.MakeHttpRequest(resourceUrl);
			StoreTime store = await _restClient.Get<StoreTime>(request);
            return store;
        }       
    }
}
