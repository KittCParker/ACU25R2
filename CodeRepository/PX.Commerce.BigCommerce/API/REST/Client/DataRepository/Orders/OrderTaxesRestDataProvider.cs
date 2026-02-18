using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderTaxesRestDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<OrdersTaxData>>
	{
		public virtual IChildRestDataProvider<OrdersTaxData> CreateInstance(IBigCommerceRestClient restClient) => new OrderTaxesRestDataProvider(restClient);
	}

	public class OrderTaxesRestDataProvider : RestDataProviderV2, IChildRestDataProvider<OrdersTaxData>
    {
        protected override string GetListUrl { get; } = "v2/orders/{parent_id}/taxes?details=true";
        protected override string GetSingleUrl { get; } = "v2/orders/{parent_id}/taxes/{id}?details=true";

        public OrderTaxesRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        public virtual async IAsyncEnumerable<OrdersTaxData> GetAll(string parentId, CancellationToken cancellationToken = default)
        {
            var segments = MakeParentUrlSegments(parentId);
            await foreach(var data in GetAll<OrdersTaxData>(null, segments, cancellationToken: cancellationToken))
				yield return data;
        }

		public virtual async Task<OrdersTaxData> GetByID(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await GetByID<OrdersTaxData>(segments);
        }

		public virtual async Task<OrdersTaxData> Create(OrdersTaxData entity, string parentId)
        {
            var segments = MakeParentUrlSegments(parentId);
            return (await Create(entity, segments));
        }

		public virtual async Task<OrdersTaxData> Update(OrdersTaxData entity, string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return  await Update(entity, segments);
        }

		public virtual async Task<bool> Delete(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await base.Delete(segments);
        }
    }
}
