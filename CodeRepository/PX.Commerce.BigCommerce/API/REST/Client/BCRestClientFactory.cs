using CommonServiceLocator;
using Newtonsoft.Json;
using PX.Commerce.Core.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	/// <summary>
	/// BCRestClientFactory
	///  </summary>
	public class BCRestClientFactory : IBCRestClientFactory
	{

		private readonly IHttpClientFactory _clientFactory;
		private readonly ICommerceLogProvider _commerceLogProvider;

		/// <summary>
		/// BCRestClientFactory
		/// </summary>
		/// <param name="clientFactory"></param>
		/// <param name="commerceLogProvider"></param>
		public BCRestClientFactory(IHttpClientFactory clientFactory, ICommerceLogProvider commerceLogProvider)
		{
			_clientFactory = clientFactory;
			_commerceLogProvider = commerceLogProvider;
		}
		/// <summary>
		/// returns BigcommerceRestClient instance
		/// </summary>
		/// <param name="binding"></param>
		/// <returns></returns>
		public IBigCommerceRestClient GetRestClient(BCBindingBigCommerce binding)
		{
			RestOptions options = new RestOptions
			{
				BaseUri = binding.StoreBaseUrl,
				XAuthClient = binding.StoreXAuthClient,
				XAuthTocken = binding.StoreXAuthToken
			};
			JsonSerializerSettings serializer = new JsonSerializerSettings
			{
				MissingMemberHandling = MissingMemberHandling.Ignore,
				NullValueHandling = NullValueHandling.Ignore,
				DefaultValueHandling = DefaultValueHandling.Ignore,
				DateFormatHandling = DateFormatHandling.IsoDateFormat,
				DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
				ContractResolver = new Core.REST.GetOnlyContractResolver()
			};
			BCRestClient client = new BCRestClient(_clientFactory, serializer, options, _commerceLogProvider.GetLogger());

			return client;
		}
	}
}
