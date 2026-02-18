using PX.Commerce.Core;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderTransactionsRestDataProviderFactory : IBCRestDataProviderFactory<IChildReadOnlyRestDataProvider<OrdersTransactionData>>
	{
		public virtual IChildReadOnlyRestDataProvider<OrdersTransactionData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new OrderTransactionsRestDataProvider(restClient);
		}
	}

	public class OrderTransactionsRestDataProvider : RestDataProviderV3, IChildReadOnlyRestDataProvider<OrdersTransactionData>
    {
		private const string id_string = "id";
		private const string parent_id_string = "parent_id";

		protected override string GetListUrl { get; } = "v3/orders/{parent_id}/transactions";
        protected override string GetSingleUrl => string.Empty; //Not implemented on Big Commerce

		public OrderTransactionsRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        public async Task<OrdersTransactionData> GetByID(string id, string parentId)
        {
			await foreach(OrdersTransactionData tran in GetAll(parentId))
			{
				if (tran.Id == id.ToLong()) return tran;
			}
			return null;
        }

		public virtual  async IAsyncEnumerable<OrdersTransactionData> GetAll(string parentId, CancellationToken cancellationToken = default)
        {
            var segments = MakeParentUrlSegments(parentId);
            await foreach(var data in GetAll<OrdersTransactionData, OrderTransactionsOptionList>(null, segments, cancellationToken))
				yield return data;
        }
    }
}
