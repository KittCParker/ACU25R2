using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
    public class WebHookRestDataProvider : RestDataProviderBase, IParentRestDataProvider<WebHookData>
    {
        protected override string GetListUrl { get; } = "/webhooks.json";
        protected override string GetSingleUrl { get; } = "/webhooks/{id}.json";
		protected override string GetSearchUrl => throw new NotImplementedException();

		public WebHookRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

        #region IParentDataRestClient
        public virtual async Task<WebHookData> Create(WebHookData entity)
        {
            var newwebhook = await base.Create<WebHookData, WebHookResponse>(entity);
            return newwebhook;
        }

		public virtual async Task<WebHookData> Update(WebHookData entity, string id)
        {
			var segments = MakeUrlSegments(id);
			return await base.Update<WebHookData, WebHookResponse>(entity, segments);
		}

		public virtual async Task<bool> Delete(string id)
        {
            var segments = MakeUrlSegments(id);
            return await base.Delete(segments);
        }

		public virtual async IAsyncEnumerable<WebHookData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
        {
            await foreach (var data in base.GetAll<WebHookData, WebHooksResponse>(filter, cancellationToken: cancellationToken))
				yield return data;
        }

		public virtual async Task<WebHookData> GetByID(string id)
        {
            var segments = MakeUrlSegments(id);
            var webhook = await GetByID<WebHookData, WebHookResponse>(segments);
            return webhook;
        }
		#endregion
	}
}
