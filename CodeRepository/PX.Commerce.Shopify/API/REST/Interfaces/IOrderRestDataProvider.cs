using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public interface IOrderRestDataProvider
	{
		Task<OrderData> CancelOrder(string orderId);
		Task<OrderData> CloseOrder(string orderId);
		Task<OrderData> Create(OrderData entity);
		Task<bool> Delete(string id);
		IAsyncEnumerable<OrderData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default);
		Task<OrderData> GetByID(string id);
		Task<OrderData> GetByID(string id, bool includedMetafields = false, bool includedTransactions = false, bool includedCustomer = true, bool includedOrderRisk = false, CancellationToken cancellationToken = default);
		Task<List<MetafieldData>> GetMetafieldsById(string id, CancellationToken cancellationToken = default);
		Task<CustomerData> GetOrderCustomer(string orderId);
		Task<List<OrderRisk>> GetOrderRisks(string orderId, CancellationToken cancellationToken = default);
		Task<OrderTransaction> GetOrderSingleTransaction(string orderId, string transactionId);
		Task<List<OrderTransaction>> GetOrderTransactions(string orderId, CancellationToken cancellationToken = default);
		Task<OrderTransaction> PostPaymentToCapture(OrderTransaction entity, string orderId);
		Task<OrderData> ReopenOrder(string orderId);
		Task<OrderData> Update(OrderData entity);
		Task<OrderData> Update(OrderData entity, string id);
	}
}
