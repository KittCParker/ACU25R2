#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Performs data operations with Draft order through Shopify's GraphQL API
/// </summary>
public class DraftOrderProvider : SPGraphQLDataProvider, IDraftOrderProvider
{
	// To reach the 3rd level object depth example Order-> lineitem -> taxLine path in the GraphQL query,
	// we set the default value to 3.
	private const int DefaultObjectPathDepth = 3;

	/// <summary>
	/// Creates a new instance of the <see cref="DraftOrderProvider"/> that uses the specified <see cref="IGraphQLAPIClient"/> and <see cref="IMapper"/>.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQL API client to use for requests.</param>
	/// <param name="mapper">The AutoMapper instance for object mapping.</param>
	public DraftOrderProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc />
	/// <summary>
	/// Creates a new draft order in the external system using the provided input.
	/// </summary>
	/// <param name="draftOrder">The draft order data to create.</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <returns>The created <see cref="DraftOrderDataGQL"/> object.</returns>
	public virtual async Task<DraftOrderDataGQL> CreateDraftOrderAsync(DraftOrderDataGQL draftOrder, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(DraftOrderCreatePayload.Arguments.Input), this.Mapper.Map<DraftOrderInput>(draftOrder)));

		var querybuilder = new GraphQLQueryBuilder
		{
			ObjectPathDepth = DefaultObjectPathDepth
		};
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(DraftOrderCreatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.DraftOrderCreate?.UserErrors);

		return response?.DraftOrderCreate?.DraftOrder;
	}

	/// <inheritdoc />
	/// <summary>
	/// Updates an existing draft order in the external system.
	/// </summary>
	/// <param name="draftOrder">The draft order data to update.</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <returns>The updated <see cref="DraftOrderDataGQL"/> object.</returns>
	public virtual async Task<DraftOrderDataGQL> UpdateDraftOrderAsync(DraftOrderDataGQL draftOrder, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(DraftOrderUpdatePayload.Arguments.Id), draftOrder.Id),
				(typeof(DraftOrderUpdatePayload.Arguments.Input), this.Mapper.Map<DraftOrderInput>(draftOrder)));

		var querybuilder = new GraphQLQueryBuilder
		{
			ObjectPathDepth = DefaultObjectPathDepth
		};
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(DraftOrderUpdatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<OrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.DraftOrderUpdate?.UserErrors);

		return response?.DraftOrderUpdate?.DraftOrder;
	}

	/// <inheritdoc />
	/// <summary>
	/// Retrieves a draft order with all details by its ID.
	/// </summary>
	/// <param name="orderId">The ID of the draft order to retrieve.</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <returns>The <see cref="DraftOrderDataGQL"/> object with details, or <c>null</c> if not found.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="orderId"/> is null or whitespace.</exception>
	public virtual async Task<DraftOrderDataGQL> GetDraftOrderWithDetailsAsync(string orderId, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(orderId))
			throw new ArgumentNullException(nameof(orderId));

		OrderQuerySubConnections subConnections = OrderQuerySubConnections.WithLineItems
					| OrderQuerySubConnections.WithMetafields;
		OrderQueryOptions queryOptions = OrderQueryOptions.CreateOptions();

		queryOptions.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.IncludedSubConnections | GraphQLQueryBuilderConfig.WithSubFields)
					.WithSubConnectionsConfig(subConnections)
					.WithQueryArguments(
					(typeof(QueryArgument.ID<DraftOrderDataGQL>), orderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.DraftOrder)),
					(typeof(QueryArgument.First<DraftOrderLineItemDataGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<DraftOrderLineItemDataGQL>), null),
					(typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize),
					(typeof(QueryArgument.After<MetafieldGQL>), null));

		var querybuilder = new GraphQLQueryBuilder
		{
			ObjectPathDepth = DefaultObjectPathDepth,
			ConnectionPathDepth = 4,
		};
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(DraftOrderDataGQL), GraphQLQueryType.Node, queryOptions);

		var orderResult = await GetSingleWithSubConnectionsAsync<DraftOrderDataGQL, DraftOrderResponse>(queryInfo, cancellationToken, nameof(DraftOrderDataGQL.LineItems), nameof(DraftOrderDataGQL.MetafieldNodes));
		if (orderResult == null) return orderResult;

		return orderResult;
	}

	/// <summary>
	/// Retrieves a draft order by its unique identifier.
	/// </summary>
	/// <param name="draftOrderId">The unique identifier of the draft order.</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <returns>The <see cref="DraftOrderDataGQL"/> object if found; otherwise, <c>null</c>.</returns>
	public virtual async Task<DraftOrderDataGQL> GetDraftOrderByIDAsync(string draftOrderId, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions graphQLQueryOptions = GraphQLQueryOptions.CreateOptions();

		graphQLQueryOptions.WithQueryArguments((typeof(QueryArgument.ID<DraftOrderDataGQL>), draftOrderId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.DraftOrder)));
		var querybuilder = new GraphQLQueryBuilder
		{
			ObjectPathDepth = DefaultObjectPathDepth,
			ConnectionPathDepth = 4,
		};

		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(DraftOrderDataGQL), GraphQLQueryType.Node, graphQLQueryOptions);
		return await GetSingleAsync<DraftOrderDataGQL, DraftOrderResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc />
	/// <summary>
	/// Retrieves a collection of draft orders from the external system, with optional filtering, sorting, and field selection.
	/// </summary>
	/// <param name="filter">The query filter to apply when retrieving draft orders.</param>
	/// <param name="queryOptions">Additional query options to customize the GraphQL request.</param>
	/// <param name="sortKeyFieldName">The field name used to sort the results. The default value is "UPDATED_AT".</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <returns>An <see cref="IAsyncEnumerable{DraftOrderDataGQL}"/> of the retrieved draft orders.</returns>
	public async IAsyncEnumerable<DraftOrderDataGQL> GetDraftOrdersAsync(IGQLFilter filter, GraphQLQueryOptions queryOptions, string sortKeyFieldName = "UPDATED_AT", [EnumeratorCancellation] CancellationToken cancellationToken = default)
	{
		queryOptions ??= GraphQLQueryOptions.CreateOptions();
		queryOptions.WithQueryArguments(
			(typeof(QueryArgument.First<DraftOrderDataGQL>),
				queryOptions.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields)
				? DefaultFetchBulkSizeWithSubfields
				: DefaultFetchBulkSize),
			(typeof(QueryArgument.After<DraftOrderDataGQL>), null),
			(typeof(OrderDataGQL.Arguments.SortKey), sortKeyFieldName)
		);

		if (filter != null)
		{
			queryOptions.WithQueryArguments((typeof(QueryArgument.Query<DraftOrderDataGQL>), filter.GetQuery()));
		}

		GraphQLQueryBuilder queryBuilder = new();
		GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(DraftOrderDataGQL), GraphQLQueryType.Connection, queryOptions);

		await foreach (DraftOrderDataGQL order in GetEntitiesDataAsync<DraftOrderDataGQL, DraftOrdersResponseData, DraftOrdersResponse>(queryInfo, cancellationToken))
		{
			yield return order;
		}
	}
}
