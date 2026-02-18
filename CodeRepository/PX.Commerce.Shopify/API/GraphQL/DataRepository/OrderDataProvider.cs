using AutoMapper;
using PX.Commerce.Core;
using PX.Commerce.Shopify.API.REST;
using PX.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <inheritdoc />
	public class OrderGQLDataProviderFactory : ISPGraphQLDataProviderFactory<OrderGQLDataProvider>
	{
		/// <inheritdoc />
		public OrderGQLDataProvider GetProvider(IGraphQLAPIClient graphQLAPIService, IMapper mapper)
		{
			return new OrderGQLDataProvider(graphQLAPIService, mapper);
		}
	}

	/// <summary>
	/// Performs data operations with companies through Shopify's GraphQL API
	/// </summary>
	public class OrderGQLDataProvider : SPGraphQLDataProvider, IOrderGQLDataProvider
	{
		private const int DefaultDelayTime = 300;
		private const int MaxAttemptApiCall = 5;
		private const int DefaultObjectPathDepth = 3;

		/// <summary>
		/// Creates a new instance of the OrderGraphQLDataProvider that uses the specified GraphQLAPIService.
		/// </summary>
		/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
		/// <param name="mapper">The AutoMapper instance.</param>
		public OrderGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
		{
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> CloseOrderAsync(string orderId, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(nameof(orderId));

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
				.WithoutFields<OrderDataGQL>(
					order => order.StaffMember)
				.WithoutFields<OrderDataGQL, OrderTransactionGQL>(
					order => order.Transactions,
					tran => tran.User,
					tran => tran.Order)
				.WithoutFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.CompanyContacts)
				.WithQueryArguments(
					(typeof(OrderClosePayload.Arguments.Input), new OrderCloseInput() { Id = orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order) }));

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(OrderClosePayload), GraphQLQueryType.Mutation, queryOptions);

			var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.OrderClose?.UserErrors);

			return response?.OrderClose?.Order;
		}

		/// <inheritdoc />
		public virtual async Task<bool> CancelOrderAsync(OrderCancelOptions cancelOptions, CancellationToken cancellationToken = default)
		{
			if (cancelOptions is null || string.IsNullOrWhiteSpace(cancelOptions?.OrderId))
				throw new ArgumentNullException(nameof(cancelOptions));

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
				.WithQueryArguments(
					(typeof(OrderCancelPayload.Arguments.NotifyCustomer), cancelOptions.ShouldNotifyCustomer),
					(typeof(OrderCancelPayload.Arguments.OrderId), cancelOptions.OrderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(OrderCancelPayload.Arguments.Reason), cancelOptions.Reason),
					(typeof(OrderCancelPayload.Arguments.Refund), cancelOptions.ShouldRefund),
					(typeof(OrderCancelPayload.Arguments.Restock), cancelOptions.ShouldRestock),
					(typeof(OrderCancelPayload.Arguments.StaffNote), cancelOptions.StaffNote ?? string.Empty));

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(OrderCancelPayload), GraphQLQueryType.Mutation, queryOptions);

			var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.OrderCancel?.UserErrors);

			return response?.OrderCancel?.Job?.Done == true;
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> CreateOrderAsync(OrderDataGQL orderData, CancellationToken cancellationToken = default)
		{
			if (orderData is null)
				throw new ArgumentNullException(nameof(orderData));

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections)
				.WithoutFields<OrderDataGQL>(
					order => order.StaffMember)
				.WithoutFields<OrderDataGQL, OrderTransactionGQL>(
					order => order.Transactions,
					tran => tran.User,
					tran => tran.Order)
				.WithoutFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.CompanyContacts)
				.WithQueryArguments(
					(typeof(OrderCreatePayload.Arguments.Order), this.Mapper.Map<OrderCreateOrderInput>(orderData)),
					(typeof(OrderCreatePayload.Arguments.Options), this.Mapper.Map<OrderCreateOptionsInput>(orderData)),
					(typeof(QueryArgument.First<OrderLineItemGQL>), orderData.LineItemsList.Count));

			GraphQLQueryBuilder queryBuilder = new() 
			{
				ObjectPathDepth = DefaultObjectPathDepth, //Connector need to reach line item variants.
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(OrderCreatePayload), GraphQLQueryType.Mutation, queryOptions);

			var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.OrderCreate?.UserErrors);

			return response?.OrderCreate?.Order;
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> OpenOrderAsync(string orderId, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(nameof(orderId));

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
				.WithoutFields<OrderDataGQL>(
					order => order.StaffMember)
				.WithoutFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.CompanyContacts)
				.WithoutFields<OrderDataGQL, OrderTransactionGQL>(
					order => order.Transactions,
					tran => tran.User,
					tran => tran.Order)
				.WithQueryArguments((typeof(OrderOpenPayload.Arguments.Input), new OrderOpenInput() { Id = orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order) }));

			GraphQLQueryBuilder queryBuilder = new()
			{
				ObjectPathDepth = DefaultObjectPathDepth, //Connector need to reach line item variants.
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(OrderOpenPayload), GraphQLQueryType.Mutation, queryOptions);

			var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.OrderOpen?.UserErrors);

			return response?.OrderOpen?.Order;
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> UpdateOrderAsync(OrderDataGQL orderData, CancellationToken cancellationToken = default)
		{
			if (orderData is null)
				throw new ArgumentNullException(nameof(orderData));

			int lineItemPageSize = orderData.LineItemsList.CheckedAny() ? orderData.LineItemsList.Count : DefaultPageSize;
			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections)
				.WithoutFields<OrderDataGQL>(
					order => order.StaffMember)
				.WithoutFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.CompanyContacts)
				.WithoutFields<OrderDataGQL, OrderTransactionGQL>(
					order => order.Transactions,
					tran => tran.User,
					tran => tran.Order)
				.WithQueryArguments(
					(typeof(OrderUpdatePayload.Arguments.Input), this.Mapper.Map<OrderInput>(orderData)),
					(typeof(QueryArgument.First<OrderLineItemGQL>), lineItemPageSize));

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 3,
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderUpdatePayload), GraphQLQueryType.Mutation, queryOptions);

			var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.OrderUpdate?.UserErrors);

			return response?.OrderUpdate?.Order;
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> GetOrderByIDAsync(string orderId, GraphQLQueryOptions graphQLQueryOptions, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(nameof(orderId));

			graphQLQueryOptions ??= GraphQLQueryOptions.CreateOptions();

			graphQLQueryOptions.WithQueryArguments((typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)));
			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 4,
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, graphQLQueryOptions);

			return await GetSingleAsync<OrderDataGQL, OrderResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		public virtual async Task<OrderDataGQL> GetOrderWithDetailsAsync(string orderId, OrderQueryOptions queryOptions = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(nameof(orderId));

			List<string> subConnections = [
				nameof(OrderDataGQL.LineItems),
				nameof(OrderDataGQL.FulfillmentOrders),
				nameof(OrderDataGQL.DiscountApplications),
				];
			int pageSizeForDetails = 3; //To reduce the cost, and consider the size of Discounts/FulfillmentOrders/ShippingLines, 3 should be a fair number.


			queryOptions ??= OrderQueryOptions.CreateOptions();
			queryOptions.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.IncludedSubConnections | GraphQLQueryBuilderConfig.WithSubFields)
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(QueryArgument.First<OrderLineItemGQL>), DefaultPageSize),
					(typeof(QueryArgument.First<DiscountApplicationGQL>), pageSizeForDetails),
					(typeof(QueryArgument.First<FulfillmentOrderGQL>), pageSizeForDetails));

			//For LineItem/Discounts/FulfillmentOrders, we only fetch the default size data if we don't use them.
			if (queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithLineItems))
			{
				queryOptions.WithQueryArguments(
					(typeof(QueryArgument.After<OrderLineItemGQL>), null));
			}
			if (queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithDiscounts))
			{
				queryOptions.WithQueryArguments(
					(typeof(QueryArgument.After<DiscountApplicationGQL>), null));
			}

			if (queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithLocations))
			{
				queryOptions.WithQueryArguments(
					(typeof(QueryArgument.After<FulfillmentOrderGQL>), null));
			}

			if (queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithShippingLines))
			{
				queryOptions.WithQueryArguments(
					(typeof(QueryArgument.First<OrderShippingLineGQL>), pageSizeForDetails),
					(typeof(QueryArgument.After<OrderShippingLineGQL>), null));
				subConnections.Add(nameof(OrderDataGQL.ShippingLines));
			}

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 4,
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, queryOptions);

			var orderResult = await GetSingleWithSubConnectionsAsync<OrderDataGQL, OrderResponse>(queryInfo, cancellationToken, [.. subConnections]);
			if (orderResult == null) return orderResult;

			await PopulateFulfillmentOrders(orderResult, cancellationToken);
			PopulateFulfillmentLocationToLineItem(orderResult);
			CloneOrderForChildTransactions([orderResult]);

			//The order query is too big if includes all query objects, it may exceed the cost points, so separate to 2 queries.
			if (queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithMetafields))
			{
				orderResult.MetafieldList = (await GetOrderMetafieldsAsync(orderId, null, cancellationToken))?.ToList();

				if (orderResult.Customer is CustomerDataGQL customerDataGQL)
					customerDataGQL.Metafields = (await GetOrderCustomerMetafieldsAsync(orderId, null, cancellationToken))?.ToList();
			}

			if ((queryOptions.SubConnections.HasFlag(OrderQuerySubConnections.WithRefundDetails)) && orderResult.Refunds.CheckedAny())
			{
				List<OrderRefundGQL> orderRefunds = [];
				foreach (OrderRefundGQL refund in orderResult.Refunds)
				{
					var resulOrderRefund = await GetOrderRefundDetailsAsync(refund.Id);
					orderRefunds.Add(resulOrderRefund);
				}
				orderResult.Refunds = orderRefunds;
				AssignOrderLineItemsToRefundLineItems(orderResult);
			}

			return orderResult;
		}

		private async Task PopulateFulfillmentOrders(OrderDataGQL orderData, CancellationToken cancellationToken = default)
		{
			foreach (FulfillmentOrderGQL fulfillmentOrder in orderData.FulfillmentOrdersList ?? [])
			{
				//For multiple fulfillmentOrders in the order,need to fetch the fulfillmentOrder again to get the lineItems in each fulfillmentOrder.
				var fulfillmentOrderWithItemDetails = await GetFulfillmentOrderByIDAsync(fulfillmentOrder.Id, cancellationToken);
				fulfillmentOrder.FulfillmentOrderLineItems = fulfillmentOrderWithItemDetails.FulfillmentOrderLineItems;
			}
		}
		
		private void PopulateFulfillmentLocationToLineItem(OrderDataGQL orderData)
		{
			if (orderData.FulfillmentOrdersList.IsNullOrEmpty())
				return;

			//If only one or less fulfillmentOrder, we can assign the Location without fetching data again
			if (orderData.FulfillmentOrdersList.Count() == 1)
			{
				string locationId = orderData.FulfillmentOrdersList.FirstOrDefault().AssignedLocation?.Location?.Id;
				orderData.LineItemsList?.ForEach(item => item.LocationId = locationId);
			}
			else
			{
				orderData.FulfillmentOrdersList.ForEach(fulfillmentOrder =>
				{
					if (fulfillmentOrder.FulfillmentOrderLineItemsList.IsNullOrEmpty())
						return;

					string locationId = fulfillmentOrder.AssignedLocation?.Location?.Id;
					orderData.LineItemsList?
						.Where(lineItem => fulfillmentOrder.FulfillmentOrderLineItemsList.Any(itemInFulfillment => itemInFulfillment.LineItem.Id == lineItem.Id))
						.ForEach(item => item.LocationId = locationId);
				});
			}
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<MetafieldGQL>> GetOrderMetafieldsAsync(string orderId, GraphQLQueryOptions queryOptions = null, CancellationToken cancellationToken = default)
		{
			queryOptions ??= GraphQLQueryOptions.CreateOptions();
			queryOptions.WithFields<OrderDataGQL>(order => order.MetafieldNodes);

			OrderDataGQL response = await GetMetafieldsAsync(orderId, queryOptions, cancellationToken);

			return response?.MetafieldList;
		}

		/// <summary>
		/// Retrieves the metafields associated with the customer of a specified order.
		/// </summary>
		/// <param name="orderId">The ID of the order whose customer metafields are to be retrieved.</param>
		/// <param name="queryOptions">Optional configuration options for the GraphQL query builder. If <c>null</c>, default options are used.</param>
		/// <param name="cancellationToken"> A token to monitor for cancellation requests.</param>
		/// <returns> The metafields of the order's customer, or <c>null</c> if none are found. </returns>
		public virtual async Task<IEnumerable<MetafieldGQL>> GetOrderCustomerMetafieldsAsync(string orderId, GraphQLQueryOptions queryOptions = null, CancellationToken cancellationToken = default)
		{
			queryOptions ??= GraphQLQueryOptions.CreateOptions();
			queryOptions.WithFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.MetafieldNodes);

			OrderDataGQL response = await GetMetafieldsAsync(orderId, queryOptions, cancellationToken);

			return response?.Customer?.Metafields;
		}

		/// <summary>
		/// Retrieves the specified order's metafields based on the provided GraphQL query options.
		/// </summary>
		/// <param name="orderId">The ID of the order to retrieve metafields for.</param>
		/// <param name="queryOptions">Configuration options for the GraphQL query builder.</param>
		/// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
		/// <returns>
		/// An <see cref="OrderDataGQL"/> instance containing the requested metafields.
		/// </returns>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="orderId"/> is null or whitespace.</exception>
		public virtual async Task<OrderDataGQL> GetMetafieldsAsync(string orderId, GraphQLQueryOptions queryOptions, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(orderId);

			queryOptions
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<MetafieldGQL>), null))
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

			GraphQLQueryBuilder querybuilder = new()
			{
				ObjectPathDepth = DefaultObjectPathDepth
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, queryOptions);

			return await GetSingleWithSubConnectionsAsync<OrderDataGQL, OrderResponse>(queryInfo, cancellationToken, nameof(OrderDataGQL.MetafieldNodes));
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<OrderShippingLineGQL>> GetOrderShippingLinesAsync(string orderId, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(orderId);

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithFields<OrderDataGQL>(order => order.ShippingLines)
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(QueryArgument.First<OrderShippingLineGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<OrderShippingLineGQL>), null)
					)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth=4
			};

			cancellationToken.ThrowIfCancellationRequested();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, queryOptions);

			return (await GetSingleWithSubConnectionsAsync<OrderDataGQL, OrderResponse>(queryInfo, cancellationToken, nameof(OrderDataGQL.ShippingLines)))?.ShippingLinesList;
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<OrderTransactionGQL>> GetOrderTransactionsAsync(string orderId, GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(orderId))
				throw new ArgumentNullException(orderId);

			graphQLQueryOptions ??= GraphQLQueryOptions.CreateOptions();

			graphQLQueryOptions
				.WithQueryArguments((typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)))
				.WithFields<OrderDataGQL>(x => x.Transactions)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields);

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				AllowRecursiveObject = true,
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, graphQLQueryOptions);

			var order = await GetSingleAsync<OrderDataGQL, OrderResponse>(queryInfo, default);
			return order.Transactions;
		}

		/// <inheritdoc />
		public async Task<FulfillmentOrderGQL> GetFulfillmentOrderByIDAsync(string fulfillmentOrderID, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(fulfillmentOrderID))
				throw new ArgumentException(nameof(fulfillmentOrderID));

			GraphQLQueryOptions queryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryArguments(
					(typeof(QueryArgument.ID<FulfillmentOrderGQL>), fulfillmentOrderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)),
					(typeof(QueryArgument.First<FulfillmentOrderLineItemGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<FulfillmentOrderLineItemGQL>), null)
					)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = 3
			};
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(FulfillmentOrderGQL), GraphQLQueryType.Node, queryOptions);

			return await GetSingleWithSubConnectionsAsync<FulfillmentOrderGQL, FulfillmentOrderGQLResponse>(queryInfo, cancellationToken, nameof(FulfillmentOrderGQL.FulfillmentOrderLineItems));
		}

		/// <inheritdoc />
		public virtual async Task<Connection<FulfillmentOrderGQL>> GetOrderFulfillmentOrdersAsync(string orderId, CancellationToken cancellationToken = default)
		{
			GraphQLQueryOptions graphQLQueryOptions = GraphQLQueryOptions
				.CreateOptions()
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(QueryArgument.First<FulfillmentOrderGQL>), 3),
					(typeof(QueryArgument.After<FulfillmentOrderGQL>), null),
					(typeof(QueryArgument.First<FulfillmentOrderLineItemGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<FulfillmentOrderLineItemGQL>), null)
				)
				.WithFields<OrderDataGQL>(x => x.Id, x => x.FulfillmentOrders)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

			GraphQLQueryBuilder queryBuilder = new()
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 3,
			};
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, graphQLQueryOptions);

			OrderDataGQL response = await GetSingleAsync<OrderDataGQL, FulfillmentOrderGQL, OrderResponse>(queryInfo, nameof(OrderDataGQL.FulfillmentOrders), cancellationToken);
			return response?.FulfillmentOrders;
		}

		/// <inheritdoc />
		public virtual async Task<OrderRefundGQL> GetOrderRefundDetailsAsync(string orderRefundId, CancellationToken cancellationToken = default)
		{
			int refundPageSize = 5;
			GraphQLQueryOptions queryOptions = GraphQLQueryOptions.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections)
				.WithoutFields<OrderRefundGQL, OrderTransactionGQL>(
					refund => refund.Transactions,
					tran => tran.User,
					tran => tran.Order)
				.WithoutFields<OrderTransactionGQL, OrderTransactionGQL>(
					tran => tran.ParentTransaction,
					parentTran => parentTran.User,
					parentTran => parentTran.Order)
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderRefundGQL>), orderRefundId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Refund)),
					(typeof(QueryArgument.First<OrderRefundLineItemGQL>), refundPageSize),
					(typeof(QueryArgument.After<OrderRefundLineItemGQL>), null),
					(typeof(QueryArgument.First<OrderTransactionGQL>), refundPageSize),
					(typeof(QueryArgument.After<OrderTransactionGQL>), null),
					(typeof(QueryArgument.First<OrderAdjustmentGQL>), refundPageSize),
					(typeof(QueryArgument.After<OrderAdjustmentGQL>), null),
					(typeof(QueryArgument.First<OrderRefundShippingLineGQL>), refundPageSize),
					(typeof(QueryArgument.After<OrderRefundShippingLineGQL>), null));

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 5, // Because we have to reach OrderRefundGQLRefundShippingLines.ShippingLine.TaxLines.PriceSet.
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderRefundGQL), GraphQLQueryType.Node, queryOptions);

			string[] subConnections = [nameof(OrderRefundGQL.RefundLineItems),
				nameof(OrderRefundGQL.Transactions),
				nameof(OrderRefundGQL.OrderAdjustments),
				nameof(OrderRefundGQL.RefundShippingLines)
			];
			return await GetSingleWithSubConnectionsAsync<OrderRefundGQL, OrderRefundResponse>(queryInfo, cancellationToken, subConnections);
		}
	
		/// <inheritdoc />
		public virtual async IAsyncEnumerable<OrderDataGQL> GetOrdersAsync(IGQLFilter filter,
			GraphQLQueryOptions queryOptions = null,
			string sortKeyFieldName = OrderSortKeys.UpdatedAt,
			[EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			const int optimizeTransactionLimit = 4;
			queryOptions ??= GraphQLQueryOptions.CreateOptions();
			queryOptions.WithQueryArguments(
				(typeof(QueryArgument.First<OrderDataGQL>),
					queryOptions.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields)
					? DefaultFetchBulkSizeWithSubfields
					: DefaultFetchBulkSize),
				(typeof(QueryArgument.After<OrderDataGQL>), null),
				(typeof(QueryArgument.First<OrderTransactionGQL>), optimizeTransactionLimit),
				(typeof(QueryArgument.After<OrderTransactionGQL>), null),
				(typeof(OrderDataGQL.Arguments.SortKey), sortKeyFieldName)
			);

			if (filter != null)
			{
				queryOptions.WithQueryArguments((typeof(QueryArgument.Query<OrderDataGQL>), filter.GetQuery()));
			}

			var queryBuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = 3
			};
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Connection, queryOptions);

			await foreach (var order in GetEntitiesDataAsync<OrderDataGQL, OrdersResponseData, OrdersResponse>(queryInfo, cancellationToken))
			{
				AssignOrderLineItemsToRefundLineItems(order);
				CloneOrderForChildTransactions([order]);
				yield return order;
			}
		}

		/// <summary>
		/// Creates a new order instance for each child transaction to prevent circular references.
		/// </summary>
		/// <param name="parentOrders">A collection of parent orders used as the source for retrieving mappable fields.</param>
		private void CloneOrderForChildTransactions(IEnumerable<OrderDataGQL> parentOrders)
		{
			if (parentOrders.IsNullOrEmpty())
				return;

			foreach ((OrderDataGQL order, OrderTransactionGQL transaction) in
				parentOrders?.SelectMany(o => o?.Transactions ?? [],
				(o, t) => (o, t)) ?? [])
			{
				transaction.Order = new()
				{
					Id = order.Id,
					SourceName = order.SourceName,
					RetailLocation = order.RetailLocation,
				};
			}
		}

		/// <summary>
		/// Updates each refund line item within <paramref name="orderData"/> by
		/// assigning the corresponding order line item from parent <see cref="OrderDataGQL"/>, based on item's ID.
		/// </summary>
		/// <param name="orderData">The order object containing the refund line items and the full set of order line items.</param>
		protected void AssignOrderLineItemsToRefundLineItems(OrderDataGQL orderData)
		{
			if (orderData?.Refunds is null)
				return;

			IEnumerable<OrderRefundLineItemGQL> refundLineItems = orderData.Refunds
				.SelectMany(orderRefundGQL => orderRefundGQL.RefundLineItemsList ?? []) ?? [];

			foreach (OrderRefundLineItemGQL refundLineItem in refundLineItems)
			{
				OrderLineItemGQL matchingOrderLineItem = orderData.LineItemsList
					.FirstOrDefault(x => x.GetNumericId() == refundLineItem.LineItemId);
				if (matchingOrderLineItem != null)
					refundLineItem.LineItem = matchingOrderLineItem;
			}
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<OrderExchangeGQL>> GetOrderExchangesAsync(string orderId, CancellationToken cancellationToken)
		{
			//The query filter is used to include the mirrored exchanges (created through shopify Admin), which are not included by default.
			string queryFilter = "include_mirrored_exchanges:true";
			GraphQLQueryOptions graphQLQueryOptions = GraphQLQueryOptions.CreateOptions()
				.WithQueryArguments(
					(typeof(QueryArgument.ID<OrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order)),
					(typeof(QueryArgument.First<OrderExchangeGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<OrderExchangeGQL>), null),
					(typeof(QueryArgument.Query<OrderExchangeGQL>), queryFilter))
				.WithFields<OrderDataGQL>(order => order.ExchangeV2s)
				.WithFields<OrderDataGQL, OrderExchangeGQL>(order => order.ExchangeV2s,
					orderExchange => orderExchange.Additions,
					orderExchange => orderExchange.Refunds,
					orderExchange => orderExchange.Returns,
					orderExchange => orderExchange.Transactions)
				.WithFields<OrderDataGQL, OrderExchangeGQL, OrderExchangeAdditionGQL>(order => order.ExchangeV2s,
					orderExchange => orderExchange.Additions,
					orderExchangeAddition => orderExchangeAddition.LineItems)
				.WithFields<OrderExchangeGQL, OrderExchangeAdditionGQL, OrderExchangeLineItemGQL>(orderExchange => orderExchange.Additions,
					orderExchangeAddition => orderExchangeAddition.LineItems,
					orderExchangeLineItem => orderExchangeLineItem.LineItem,
					orderExchangeLineItem => orderExchangeLineItem.Quantity,
					orderExchangeLineItem => orderExchangeLineItem.Sku)
				.WithoutFields<OrderExchangeGQL, OrderTransactionGQL>(
					orderExchange => orderExchange.Transactions,
					orderTransaction => orderTransaction.User)
				.WithoutFields<OrderTransactionGQL, OrderTransactionGQL>(
					orderTransaction => orderTransaction.ParentTransaction,
					parentTransaction => parentTransaction.User)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

			var querybuilder = new GraphQLQueryBuilder
			{
				ObjectPathDepth = DefaultObjectPathDepth,
				ConnectionPathDepth = 5,
			};
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(OrderDataGQL), GraphQLQueryType.Node, graphQLQueryOptions);

			return (await GetSingleAsync<OrderDataGQL, OrderExchangeGQL, OrderResponse>(queryInfo, nameof(OrderDataGQL.ExchangeV2s), cancellationToken))?.ExchangeV2s?.Nodes;
		}
	}
}
