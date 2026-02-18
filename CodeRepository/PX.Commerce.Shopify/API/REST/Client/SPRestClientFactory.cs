using Newtonsoft.Json;
using PX.Commerce.Core.Logging;
using System.Net.Http;

namespace PX.Commerce.Shopify.API.REST
{
	public class ShopifyRestClientFactory : IShopifyRestClientFactory
	{
		private readonly IHttpClientFactory _clientFactory;
		private readonly ICommerceLogProvider _commerceLogProvider;

		public ShopifyRestClientFactory(IHttpClientFactory clientFactory, ICommerceLogProvider commerceLogProvider)
		{
			_clientFactory = clientFactory;
			_commerceLogProvider = commerceLogProvider;
		}

		/// <summary>
		/// gets Shopify rest Client
		/// </summary>
		/// <param name="binding"></param>
		/// <returns></returns>
		public IShopifyRestClient GetRestClient(BCBindingShopify binding)
		{
			RestOptions options = new RestOptions
			{
				BaseUri = binding.ShopifyApiBaseUrl.Trim(),
				ApiToken = binding.ShopifyAccessToken,
				SharedSecret = binding.StoreSharedSecret,
				ApiCallLimit = binding.ApiCallLimit.Value
			};
			
			JsonSerializerSettings jsonSerializerSettings = new JsonSerializerSettings()
			{
				MissingMemberHandling = MissingMemberHandling.Ignore,
				DateFormatHandling = DateFormatHandling.IsoDateFormat,
				DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
				Formatting = Formatting.Indented,
				ContractResolver = new Core.REST.GetOnlyContractResolver(),
				ReferenceLoopHandling = ReferenceLoopHandling.Ignore
			};
			SPRestClient client = new SPRestClient(_clientFactory, jsonSerializerSettings, options, _commerceLogProvider.GetLogger());

			return client;
		}
	}
}
