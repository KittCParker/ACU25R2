using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderShippingAddressesRestDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<OrdersShippingAddressData>>
	{
		public virtual IChildRestDataProvider<OrdersShippingAddressData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new OrderShippingAddressesRestDataProvider(restClient);
		}
	}

	public class OrderShippingAddressesRestDataProvider : RestDataProviderV2, IChildRestDataProvider<OrdersShippingAddressData>
    {
        protected override string GetListUrl { get; }   = "v2/orders/{parent_id}/shipping_addresses";
        protected override string GetSingleUrl { get; } = "v2/orders/{parent_id}/shipping_addresses/{id}";

        public OrderShippingAddressesRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        public virtual async IAsyncEnumerable<OrdersShippingAddressData> GetAll(string parentId, CancellationToken cancellationToken = default)
        {
            var segments = MakeParentUrlSegments(parentId);
            await foreach(var data in GetAll<OrdersShippingAddressData>(null, segments, cancellationToken: cancellationToken))
				yield return data;
        }

		public virtual async Task<OrdersShippingAddressData> GetByID(string parentId, string id)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await GetByID<OrdersShippingAddressData>(segments);
        }

		public virtual async Task<OrdersShippingAddressData> Create(OrdersShippingAddressData entity, string parentId)
        {
            var segments = MakeParentUrlSegments(parentId);
            return await Create(entity, segments);
        }

		public virtual async Task<OrdersShippingAddressData> Update(OrdersShippingAddressData entity, string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await Update(entity, segments);
        }

		public virtual async Task<bool> Delete(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await base.Delete(segments);
        }
    }
}
