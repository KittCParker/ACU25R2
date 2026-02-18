using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for performing CRUD tasks with orders in an external system.
	/// </summary>
	public interface IOrderGQLDataProvider : IGQLDataProviderBase
	{
		/// <summary>
		/// Close the order
		/// </summary>
		/// <param name="orderId">The order ID</param>
		/// <param name="cancellationToken"></param>
		/// <returns>The closed order</returns>
		public Task<OrderDataGQL> CloseOrderAsync(string orderId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Cancels an order asynchronously.
		/// </summary>
		/// <param name="cancelOptions">Options for canceling the order.</param>
		/// <param name="cancellationToken">Token for task cancellation.</param>
		/// <returns>Returns true if the order is successfully canceled.</returns>
		public Task<bool> CancelOrderAsync(OrderCancelOptions cancelOptions, CancellationToken cancellationToken = default);

		/// <summary>
		/// Creates an order asynchronously.
		/// </summary>
		/// <param name="orderData">Order details.</param>
		/// <param name="cancellationToken">Token for task cancellation.</param>
		/// <returns>Returns the created order if it successfulcreated, otherwise it may be null</returns>
		public Task<OrderDataGQL> CreateOrderAsync(OrderDataGQL orderData, CancellationToken cancellationToken = default);

		/// <summary>
		/// Open the order
		/// </summary>
		/// <param name="orderId">The order ID</param>
		/// <param name="cancellationToken"></param>
		/// <returns>The opened order</returns>
		public Task<OrderDataGQL> OpenOrderAsync(string orderId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Updates an order asynchronously.
		/// </summary>
		/// <param name="orderData">Order details.</param>
		/// <param name="cancellationToken">Token for task cancellation.</param>
		/// <returns>Returns the updated order.</returns>
		public Task<OrderDataGQL> UpdateOrderAsync(OrderDataGQL orderData, CancellationToken cancellationToken = default);

		/// <summary>
		/// Retrieves an order by ID asynchronously.
		/// </summary>
		/// <param name="orderId">Order ID.</param>
		/// <param name="graphQLQueryOptions">GraphQL query options.</param>
		/// <param name="cancellationToken">Token for task cancellation.</param>
		/// <returns>Returns the requested order.</returns>
		public Task<OrderDataGQL> GetOrderByIDAsync(string orderId, GraphQLQueryOptions graphQLQueryOptions, CancellationToken cancellationToken = default);

		/// <summary>
		/// Gets the Order details with the specified ID
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="queryOptions">The query options for fetching the order</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved order data.</returns>
		public Task<OrderDataGQL> GetOrderWithDetailsAsync(string orderId, OrderQueryOptions queryOptions = null, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get the metafields of the specified order
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="queryOptions">Configuration options to be user in query builder.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved data list of <see cref="MetafieldGQL"/> instance.</returns>
		public Task<IEnumerable<MetafieldGQL>> GetOrderMetafieldsAsync(string orderId, GraphQLQueryOptions queryOptions = null, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get the Shippings Lines of the specified order
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved data list of <see cref="OrderShippingLineGQL"/> instance.</returns>
		public Task<IEnumerable<OrderShippingLineGQL>> GetOrderShippingLinesAsync(string orderId, CancellationToken cancellationToken);

		/// <summary>
		/// Get the Transactions of the specified order
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="graphQLQueryOptions">Configuration options to be user in query builder.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved sequence of order transactions.</returns>
		public Task<IEnumerable<OrderTransactionGQL>> GetOrderTransactionsAsync(string orderId, GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default);

		/// <summary>
		/// Retrieves fulfillment order details by ID asynchronously.
		/// </summary>
		/// <param name="fulfillmentOrderID">Fulfillment order ID.</param>
		/// <param name="cancellationToken">Token for task cancellation.</param>
		/// <returns>Returns the requested fulfillment order.</returns>
		public Task<FulfillmentOrderGQL> GetFulfillmentOrderByIDAsync(string fulfillmentOrderID, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get the FulfillmentOrders of the specified order.
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved fulfillment orders connection.</returns>
		public Task<Connection<FulfillmentOrderGQL>> GetOrderFulfillmentOrdersAsync(string orderId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get specified order refund details
		/// </summary>
		/// <param name="orderRefundId">The refundID to be retrieved.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The fetched refund.</returns>
		public Task<OrderRefundGQL> GetOrderRefundDetailsAsync(string orderRefundId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Retrieves a collection of orders from the external system, with optional filtering, sorting, and field selection.
		/// </summary>
		/// <param name="filter">The query filter to apply when retrieving orders.</param>
		/// <param name="sortKeyFieldName">The field name used to sort the results. The default value is <see cref="OrderSortKeys.UpdatedAt"/>.</param>
		/// <param name="queryOptions">Additional query options to customize the GraphQL request.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The retrieved order data.</returns>
		public IAsyncEnumerable<OrderDataGQL> GetOrdersAsync(IGQLFilter filter, GraphQLQueryOptions queryOptions, string sortKeyFieldName = OrderSortKeys.UpdatedAt, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get all Order exchanges data from a specific order ID
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns></returns>
		public Task<IEnumerable<OrderExchangeGQL>> GetOrderExchangesAsync(string orderId, CancellationToken cancellationToken = default);
	}
}
