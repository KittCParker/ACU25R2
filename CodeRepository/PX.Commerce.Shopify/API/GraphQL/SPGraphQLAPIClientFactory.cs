using System;
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Factory for Shopify GraphQL API Clients.
	/// </summary>
	public class SPGraphQLAPIClientFactory : ISPGraphQLAPIClientFactory
	{
		private static readonly string APIVersion = SPHelper.GetAPIDefaultVersion();
		private readonly Serilog.ILogger _logger;

		/// <summary>
		/// Initializes a new instance of the <see cref="SPGraphQLAPIClientFactory"/> class.
		/// </summary>
		/// <param name="logger">The logger.</param>
		public SPGraphQLAPIClientFactory(Serilog.ILogger logger) =>
			_logger = logger;

		/// <summary>
		/// Returns a Shopify GraphQL API client for the specified store.
		/// </summary>
		/// <param name="binding">The binding of the store to return the binding for.</param>
		/// <param name="apiVersion">The specified API version</param>
		/// <returns>The GraphQL API Client for the specified store.</returns>
		public SPGraphQLAPIClient GetClient(BCBindingShopify binding, string apiVersion = null)
		{
			if(binding == null) throw new ArgumentNullException(nameof(binding));

			var endpoint = string.Format(ShopifyGraphQLConstants.Endpoint, binding.ShopifyApiBaseUrl, apiVersion ?? APIVersion);

			return new SPGraphQLAPIClient(endpoint, binding.ShopifyAccessToken, _logger, new JsonSerializerSettings()
			{
				MissingMemberHandling = MissingMemberHandling.Ignore,
				DateFormatHandling = DateFormatHandling.IsoDateFormat,
				DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
				Formatting = Formatting.Indented,
				ContractResolver = new Core.REST.GetOnlyContractResolver(),
				ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
				NullValueHandling = NullValueHandling.Ignore,
			});
		}
	}
}
