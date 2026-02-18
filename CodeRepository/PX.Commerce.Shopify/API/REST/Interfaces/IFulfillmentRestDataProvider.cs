using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public interface IFulfillmentRestDataProvider
	{
		Task<FulfillmentData> CancelFulfillment(string orderId, string fulfillmentId);

		Task<FulfillmentData> Create(FulfillmentData entity, string orderId);

		Task<bool> Delete(string fulfillmentId, string orderId = null);

		IAsyncEnumerable<FulfillmentData> GetAll(string orderId, IFilter filter = null, CancellationToken cancellationToken = default);

		IAsyncEnumerable<FulfillmentData> GetAllWithoutParent(IFilter filter = null);

		Task<FulfillmentData> GetByID(string orderId, string fulfillmentId);

		Task<FulfillmentData> Update(FulfillmentData entity, string orderId, string fulfillmentId);

		Task<FulfillmentData> UpdateFulfillmentTracking(FulfillmentData entity, string orderId, string fulfillmentId);
	}
}
