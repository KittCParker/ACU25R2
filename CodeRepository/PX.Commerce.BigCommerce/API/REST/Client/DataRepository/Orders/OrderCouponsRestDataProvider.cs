using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderCouponsRestDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<OrdersCouponData>>
	{
		public virtual IChildRestDataProvider<OrdersCouponData> CreateInstance(IBigCommerceRestClient restClient) => new OrderCouponsRestDataProvider(restClient);
	}

	public class OrderCouponsRestDataProvider : RestDataProviderV2, IChildRestDataProvider<OrdersCouponData>
    {
        protected override string GetListUrl { get; } = "v2/orders/{parent_id}/coupons";
        protected override string GetSingleUrl { get; } = "v2/orders/{parent_id}/coupons/{id}";

        public OrderCouponsRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

		public virtual async IAsyncEnumerable<OrdersCouponData> GetAll(string parentId, CancellationToken cancellationToken = default)
		{
			var segments = MakeParentUrlSegments(parentId);
			await foreach(var data in GetAll<OrdersCouponData>(null, segments, cancellationToken: cancellationToken))
				yield return data;
		}

		public virtual async Task<OrdersCouponData> GetByID(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await GetByID<OrdersCouponData>(segments);
        }

		public virtual async Task<OrdersCouponData> Create(OrdersCouponData entity, string parentId)
        {
            var segments = MakeParentUrlSegments(parentId);
            return await Create(entity, segments);
        }

		public virtual async Task<OrdersCouponData> Update(OrdersCouponData entity, string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await Update(entity, segments);
        }

		public virtual async Task<bool> Delete(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await Delete(segments);
        }
    }
}
