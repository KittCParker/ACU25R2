using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
    public class WebHookRestDataProvider : RestDataProviderV2, IParentRestDataProvider<WebHookData>
    {
        protected override string GetListUrl { get; } = "v2/hooks";
        protected override string GetSingleUrl { get; } = "v2/hooks/{id}";

        public WebHookRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        #region IParentDataRestClient
        public virtual async Task<WebHookData> Create(WebHookData webhook)
        {
            var newwebhook = await base.Create(webhook);
            return newwebhook;
        }

		public virtual async Task<WebHookData> Update(WebHookData customer, string id)
        {
			throw new NotImplementedException();
		}

		public virtual async Task<bool> Delete(string id)
		{
			var segments = MakeUrlSegments(id);
			return await Delete(segments);
		}

		public virtual async Task<bool> Delete(string id, WebHookData order)
        {
            return await Delete(id);
        }

		public virtual async IAsyncEnumerable<WebHookData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
        {
			await foreach(var data in base.GetAll<WebHookData>(filter, cancellationToken: cancellationToken))
				yield return data;
        }

		public virtual async Task<WebHookData> GetByID(string webhookId)
        {
            var segments = MakeUrlSegments(webhookId);
            var customer = await GetByID<WebHookData>(segments);
            return customer;
        }
		#endregion
	}
}
