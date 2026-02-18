using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IOrderMetaFieldRestDataProvider
	{
		Task<OrdersMetaFieldData> Create(OrdersMetaFieldData entity, string parentId);
		IAsyncEnumerable<OrdersMetaFieldData> GetAll(IFilter filter, string parentId, CancellationToken cancellationToken = default);
		Task<OrdersMetaFieldData> Update(OrdersMetaFieldData entity, string id, string parentId);
	}
}
