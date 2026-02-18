using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Core.Model;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
    public class InventoryItemRestDataProvider : RestDataProviderBase,  IParentRestDataProvider<InventoryItemData>
    {
        protected override string GetListUrl   { get; } = "inventory_items.json";
        protected override string GetSingleUrl { get; } = "inventory_items/{id}.json";
		protected override string GetSearchUrl => throw new NotImplementedException();

		public InventoryItemRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

		public virtual async Task<InventoryItemData> Create(InventoryItemData entity) => throw new NotImplementedException();

		public virtual async  Task<InventoryItemData> Update(InventoryItemData entity) => await Update(entity, entity.Id.ToString());
		public virtual async Task<InventoryItemData> Update(InventoryItemData entity, string id)
		{
			var segments = MakeUrlSegments(id);
			return await base.Update<InventoryItemData, InventoryItemResponse>(entity, segments);
		}

		public virtual async Task<bool> Delete(InventoryItemData entity, string id) => await Delete(id);

		public virtual async Task<bool> Delete(string id)
		{
			var segments = MakeUrlSegments(id);
			return await Delete(segments);
		}

		public virtual async IAsyncEnumerable<InventoryItemData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
		{
			await foreach(var data in GetAll<InventoryItemData, InventoryItemsResponse>(filter, cancellationToken: cancellationToken))
				yield return data;
		}

		public virtual async Task<InventoryItemData> GetByID(string id)
		{
			var segments = MakeUrlSegments(id);
			var entity = await base.GetByID<InventoryItemData, InventoryItemResponse>(segments);
			return entity;
		}
	}
}
