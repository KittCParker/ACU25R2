using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public class MetafieldRestDataProvider : RestDataProviderBase, IParentRestDataProvider<MetafieldData>
	{
		protected override string GetListUrl { get; } = "metafields.json";
		protected override string GetSingleUrl { get; } = "metafields/{id}.json";
		protected override string GetSearchUrl => throw new NotImplementedException();

		public MetafieldRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

		#region IParentDataRestClient
		public virtual async Task<MetafieldData> Create(MetafieldData entity)
		{
			var result = await base.Create<MetafieldData, MetafieldResponse>(entity);
			return result;
		}

		public virtual async Task<MetafieldData> Update(MetafieldData entity, string id)
		{
			var segments = MakeUrlSegments(id);
			return await base.Update<MetafieldData, MetafieldResponse>(entity, segments);
		}

		public virtual async Task<bool> Delete(string id)
		{
			var segments = MakeUrlSegments(id);
			return await base.Delete(segments);
		}

		public virtual async IAsyncEnumerable<MetafieldData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
		{
			 await foreach (var data in base.GetAll<MetafieldData, MetafieldsResponse>(filter, cancellationToken: cancellationToken))
				yield return data;
		}

		public virtual async Task<MetafieldData> GetByID(string id)
		{
			var segments = MakeUrlSegments(id);
			var result = await GetByID<MetafieldData, MetafieldResponse>(segments);
			return result;
		}

		public virtual async Task<MetafieldData> GetMetafieldBySpecifiedUrl(string url, string id)
		{
			var request = BuildRequest(url, nameof(GetMetafieldBySpecifiedUrl), MakeUrlSegments(id), null);
			return await ShopifyRestClient.Get<MetafieldData, MetafieldResponse>(request);
		}

		#endregion
	}
}
