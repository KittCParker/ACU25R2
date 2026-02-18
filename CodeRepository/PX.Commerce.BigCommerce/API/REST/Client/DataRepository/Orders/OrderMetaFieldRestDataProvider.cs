using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderMetaFieldRestDataProviderFactory : IBCRestDataProviderFactory<IOrderMetaFieldRestDataProvider>
	{
		public virtual IOrderMetaFieldRestDataProvider CreateInstance(IBigCommerceRestClient restClient) => new OrderMetaFieldRestDataProvider(restClient);
	}

	public class OrderMetaFieldRestDataProvider : RestDataProviderV3, IOrderMetaFieldRestDataProvider
	{
		protected override string GetListUrl { get; } = "v3/orders/{parent_id}/metafields";

		protected override string GetSingleUrl { get; } = "v3/orders/{parent_id}/metafields/{id}";

		public OrderMetaFieldRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
			_restClient = restClient;
		}

		public virtual async Task<OrdersMetaFieldData> Create(OrdersMetaFieldData entity, string parentId)
		{
			var segments = MakeParentUrlSegments(parentId);
			return await  base.Create(entity, segments);
		}

		public virtual async IAsyncEnumerable<OrdersMetaFieldData> GetAll(IFilter filter, string parentId, CancellationToken cancellationToken = default)
		{
			var segments = MakeParentUrlSegments(parentId);

			await foreach(var data in base.GetAll<OrdersMetaFieldData, OrdersMetaFieldList>(filter, segments, cancellationToken))
				yield return data;
		}

		public virtual async Task<OrdersMetaFieldData> Update(OrdersMetaFieldData entity, string id, string parentId)
		{
			var segments = MakeUrlSegments(id, parentId);
			return await base.Update(entity, segments);
		}
	}
}
