using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public class InventoryLevelRestDataProviderFactory : ISPRestDataProviderFactory<IInventoryLevelRestDataProvider<InventoryLevelData>>
	{
		public virtual IInventoryLevelRestDataProvider<InventoryLevelData> CreateInstance(IShopifyRestClient restClient) => new InventoryLevelRestDataProvider(restClient);
	}

	public class InventoryLevelRestDataProvider : RestDataProviderBase, IInventoryLevelRestDataProvider<InventoryLevelData>
	{
		protected override string GetListUrl { get; } = "inventory_levels.json";
		protected override string GetSingleUrl => throw new NotImplementedException();
		protected override string GetSearchUrl => throw new NotImplementedException();
		private string GetDeleteUrl { get; } = "inventory_levels.json?inventory_item_id={0}&location_id={1}";
		private string GetPostSetUrl { get; } = "inventory_levels/set.json";
		private string GetPostAdjustUrl { get; } = "inventory_levels/adjust.json";
		private string GetPostConnectUrl { get; } = "inventory_levels/connect.json";

		public InventoryLevelRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

		public virtual async Task<InventoryLevelData> Create(InventoryLevelData entity) => throw new NotImplementedException();

		public virtual async Task<InventoryLevelData> Update(InventoryLevelData entity) => throw new NotImplementedException();
		public virtual async Task<InventoryLevelData> Update(InventoryLevelData entity, string id) => throw new NotImplementedException();

		public virtual async Task<bool> Delete(InventoryLevelData entity, string id) => throw new NotImplementedException();

		public virtual async Task<bool> Delete(string id) => throw new NotImplementedException();

		public virtual async Task<bool> Delete(string inventoryItemId, string inventoryLocationId)
		{
			var request = BuildRequest(string.Format(GetDeleteUrl, inventoryItemId, inventoryLocationId), nameof(Delete), null, null);
			return await ShopifyRestClient.Delete(request);
		}

		public virtual async IAsyncEnumerable<InventoryLevelData> GetAll(IFilter filter, CancellationToken cancellationToken = default)
		{
			if (filter == null) throw new PXException(ShopifyMessages.InventoryLevelGetAllNoFilter);
			await foreach (var data in GetAll<InventoryLevelData, InventoryLevelsResponse>(filter, cancellationToken: cancellationToken))
				yield return data;
		}

		public virtual async Task<InventoryLevelData> GetByID(string id) => throw new NotImplementedException();

		public virtual async Task<InventoryLevelData> AdjustInventory(InventoryLevelData entity)
		{
			var request = BuildRequest(GetPostAdjustUrl, nameof(AdjustInventory), null, null);
			return await ShopifyRestClient.Post<InventoryLevelData, InventoryLevelResponse>(request, entity, false);
		}

		public virtual async Task<InventoryLevelData> SetInventory(InventoryLevelData entity)
		{
			var request = BuildRequest(GetPostSetUrl, nameof(SetInventory), null, null);
			return await ShopifyRestClient.Post<InventoryLevelData, InventoryLevelResponse>(request, entity, false);
		}

		public virtual async Task<InventoryLevelData> ConnectInventory(InventoryLevelData entity)
		{
			var request = BuildRequest(GetPostConnectUrl, nameof(ConnectInventory), null, null);
			return await ShopifyRestClient.Post<InventoryLevelData, InventoryLevelResponse>(request, entity, false);
		}
	}
}
