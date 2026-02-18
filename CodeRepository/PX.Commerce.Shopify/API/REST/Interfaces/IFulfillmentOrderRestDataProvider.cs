using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public interface IFulfillmentOrderRestDataProvider
	{
		Task<FulfillmentOrder> ReleaseOpenFulfillment(string fulfillmentOrderId);

		Task<FulfillmentOrder> OpenFulfillmentOrder(string fulfillmentOrderId);

		Task<FulfillmentOrder> CancelFulfillmentOrder(string fulfillmentOrderId);

		Task<FulfillmentOrder> HoldFulfillmentOrder(FulfillmentOrder fulfillmentOrder, string fulfillmentOrderId);

		Task<FulfillmentOrder> MoveFulfillmentOrder(long? locationId, string fulfillmentOrderId);

		Task<FulfillmentOrder> CloseFulfillmentOrder(string fulfillmentOrderId, string message = null);

		//bool Delete(string fulfillmentId, string orderId = null);

		IAsyncEnumerable<FulfillmentOrder> GetAll(string orderId, IFilter filter = null, CancellationToken cancellationToken = default);

		//IEnumerable<FulfillmentOrder> GetAllWithoutParent(IFilter filter = null);

		Task<FulfillmentOrder> GetByID(string fulfillmentOrderId, string parentID = null);

		//FulfillmentOrder Update(FulfillmentOrder entity, string parentId, string id);
	}
}
