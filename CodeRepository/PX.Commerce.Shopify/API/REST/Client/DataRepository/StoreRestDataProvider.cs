using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public class StoreRestDataProviderFactory : ISPRestDataProviderFactory<IStoreRestDataProvider>
	{
		public virtual IStoreRestDataProvider CreateInstance(IShopifyRestClient restClient) => new StoreRestDataProvider(restClient);
	}

	public class StoreRestDataProvider : RestDataProviderBase, IStoreRestDataProvider
	{
		public StoreRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

		protected override string GetListUrl => throw new NotImplementedException();

		protected override string GetSingleUrl => "shop.json";


		protected override string GetSearchUrl => throw new NotImplementedException();
		private string GetShippingZoneUrl => "shipping_zones.json";

		public virtual async Task<StoreData> Get(CancellationToken cancellationToken = default)
		{
			var request = BuildRequest(GetSingleUrl, nameof(this.Get));
			var (data, headers) = await ShopifyRestClient.GetWithHeaders<StoreData, StoreResponse>(request,cancellationToken);
			var responseTime = headers.FirstOrDefault(x => string.Equals(x.Key, "Date", StringComparison.OrdinalIgnoreCase));
			if (responseTime.Value != null && DateTime.TryParse(responseTime.Value.FirstOrDefault()?.ToString(), out var serverTime))
			{
				data.ResponseTime = serverTime;
			}

			var paraLimit = headers.FirstOrDefault(x => string.Equals(x.Key, "X-Shopify-Shop-Api-Call-Limit", StringComparison.OrdinalIgnoreCase));
			if (paraLimit.Value != null)
			{
				var numStr = paraLimit.Value.FirstOrDefault()?.ToString()?.Split('/');
				if (numStr != null && numStr.Length == 2)
				{
					data.ApiCapacity = int.Parse(numStr[1]);
					data.ApiAvailable = data.ApiCapacity - int.Parse(numStr[0]);
				}
			}

			var apiVersion = headers.FirstOrDefault(x => string.Equals(x.Key, "X-Shopify-API-Version", StringComparison.OrdinalIgnoreCase));

			if (apiVersion.Value != null)
			{
				data.ApiVersion = apiVersion.Value.FirstOrDefault();
			}
			return data;
		}

		public virtual async Task<List<ShippingZoneData>> GetShippingZones(CancellationToken cancellationToken = default)
		{
			var shippingzones = new List<ShippingZoneData>();
			var request = BuildRequest(GetShippingZoneUrl, nameof(GetShippingZones));
			await foreach (var data in ShopifyRestClient.GetAll<ShippingZoneData, ShippingZonesResponse>(request, cancellationToken))
				shippingzones.Add(data);
			return shippingzones;

		}
	}
}
