#nullable enable

using PX.Commerce.Core;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Threading;
using System;
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Performs data operations with fulfillment order through Shopify's GraphQL API.
/// </summary>
public class FulfillmentOrderGQLDataProvider : SPGraphQLDataProvider, IFulfillmentOrderGQLDataProvider
{
	/// <summary>
	/// Creates a new instance of the <see cref="FulfillmentOrderGQLDataProvider"/> that uses the specified GraphQLAPIService.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public FulfillmentOrderGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	///<inheritdoc/>
	/// <exception cref="ArgumentException">Thrown when <paramref name="fulfillmentOrderID"/> is <c>null</c> or an empty string.</exception>
	public async Task<(FulfillmentOrderGQL? CanceledFulfillmentOrder, FulfillmentOrderGQL? ReplacementFulfillmentOrder)> CancelFulfillmentOrderByIDAsync(
		string fulfillmentOrderID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(fulfillmentOrderID))
			throw new ArgumentException(nameof(fulfillmentOrderID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(FulfillmentOrderCancelPayload.Arguments.Id), fulfillmentOrderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);
		
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentOrderCancelPayload), GraphQLQueryType.Mutation, queryOptions);
		FulfillmentOrderMutation response = await MutationAsync<FulfillmentOrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentOrderCancelPayload?.UserErrors);

		return (response?.FulfillmentOrderCancelPayload?.FulfillmentOrder, response?.FulfillmentOrderCancelPayload?.ReplacementFulfillmentOrder);
	}

	///<inheritdoc/>
	/// <exception cref="ArgumentException">Thrown when <paramref name="fulfillmentOrderID"/> is <c>null</c> or an empty string.</exception>
	public async Task<FulfillmentOrderGQL?> GetFulfillmentOrderByIDAsync(string fulfillmentOrderID, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(fulfillmentOrderID))
			throw new ArgumentException(nameof(fulfillmentOrderID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(QueryArgument.ID<FulfillmentOrderGQL>), fulfillmentOrderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)),
				(typeof(QueryArgument.First<FulfillmentOrderLineItemGQL>), DefaultPageSize),
				(typeof(QueryArgument.After<FulfillmentOrderLineItemGQL>), null!),
				(typeof(QueryArgument.First<FulfillmentGQL>), DefaultPageSize),
				(typeof(QueryArgument.After<FulfillmentGQL>), null!),
				(typeof(QueryArgument.First<FulfillmentLineItemGQL>), DefaultPageSize),
				(typeof(QueryArgument.After<FulfillmentLineItemGQL>), null!)
				)
			.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

		GraphQLQueryBuilder queryBuilder = new()
		{
			ConnectionPathDepth = 3
		};
		GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(FulfillmentOrderGQL), GraphQLQueryType.Node, queryOptions);

		return await GetSingleAsync<FulfillmentOrderGQL, FulfillmentOrderGQLResponse>(queryInfo, cancellationToken);
	}

	///<inheritdoc/>
	public virtual async IAsyncEnumerable<FulfillmentOrderGQL> GetFulfillmentOrdersAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		IGQLFilter filter,
		bool includeClosed = false,
		string sortKeyFieldName = null!,
		[EnumeratorCancellation] CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly)
	{
		Dictionary<Type, object> variables = new()
		{
			{ typeof(QueryArgument.First<FulfillmentOrderGQL>), graphQLQueryConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields)
				? DefaultFetchBulkSizeWithSubfields
				: DefaultFetchBulkSize},
			{ typeof(QueryArgument.After<FulfillmentOrderGQL>), null!},
			{ typeof(FulfillmentOrderGQL.Arguments.IncludeClosed), includeClosed},
			{ typeof(FulfillmentOrderGQL.Arguments.SortKey), sortKeyFieldName},
		};

		if (filter != null)
			variables[typeof(QueryArgument.Query<OrderDataGQL>)] = filter.GetQuery();

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(
			typeof(FulfillmentOrderGQL),
			GraphQLQueryType.Connection,
			variables,
			graphQLQueryConfig,
			specifiedFieldsOnly);
		IAsyncEnumerable<FulfillmentOrderGQL> fulfillmentOrders =
			GetEntitiesDataAsync<FulfillmentOrderGQL, FulfillmentOrdersGQLResponseData, FulfillmentOrdersGQLResponse>(queryInfo, cancellationToken);

		await foreach (FulfillmentOrderGQL fulfillmentOrderGQL in fulfillmentOrders ?? AsyncEnumerable.Empty<FulfillmentOrderGQL>())
			yield return fulfillmentOrderGQL;
	}

	///<inheritdoc/>
	public async Task<(FulfillmentOrderGQL? FulfillmentOrder, FulfillmentOrderGQL? RemainingFulfillmentOrder)> HoldFulfillmentOrderAsync(
		string fulfillmentOrderID,
		FulfillmentOrderGQL fulfillmentOrderGQL,
		CancellationToken cancellationToken = default
	)
	=> await HoldFulfillmentOrderAsync(fulfillmentOrderID, fulfillmentOrderGQL, GraphQLQueryBuilderConfig.Default, cancellationToken);

	///<inheritdoc/>
	/// <exception cref="ArgumentException">
	/// Thrown when <paramref name="fulfillmentOrderID"/> and <paramref name="fulfillmentOrderGQL"/> are <c>null</c> or an empty string.</exception>
	public async Task<(FulfillmentOrderGQL? FulfillmentOrder, FulfillmentOrderGQL? RemainingFulfillmentOrder)> HoldFulfillmentOrderAsync(
		string fulfillmentOrderID,
		FulfillmentOrderGQL fulfillmentOrderGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(fulfillmentOrderID))
			throw new ArgumentException(nameof(fulfillmentOrderID));

		if (fulfillmentOrderGQL == null)
			throw new ArgumentException(nameof(fulfillmentOrderGQL));

		FulfillmentOrderHoldInput fulfillmentOrderHoldInput = Mapper.Map<FulfillmentOrderHoldInput>(fulfillmentOrderGQL);
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(FulfillmentOrderHoldPayload.Arguments.Id), fulfillmentOrderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)),
				(typeof(FulfillmentOrderHoldPayload.Arguments.Input), fulfillmentOrderHoldInput))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentOrderHoldPayload), GraphQLQueryType.Mutation, queryOptions);
		FulfillmentOrderMutation response = await MutationAsync<FulfillmentOrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentOrderHoldPayload?.UserErrors);

		return (response?.FulfillmentOrderHoldPayload?.FulfillmentOrder, response?.FulfillmentOrderHoldPayload?.RemainingFulfillmentOrder);
	}

	///<inheritdoc/>
	/// <exception cref="ArgumentException">
	/// Thrown when <paramref name="fulfillmentOrder.Id"/> or <paramref name="newLocationID"/> are <c>null</c> or an empty string.</exception>
	public async Task<(FulfillmentOrderGQL? OriginalFulfillmentOrder, FulfillmentOrderGQL? MovedFulfillmentOrder)> MoveFulfillmentOrderAsync(
		FulfillmentOrderGQL fulfillmentOrder,
		string newLocationID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(fulfillmentOrder?.Id))
			throw new ArgumentException(nameof(fulfillmentOrder.Id));

		if (string.IsNullOrWhiteSpace(newLocationID))
			throw new ArgumentException(nameof(newLocationID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
					(typeof(FulfillmentOrderMovePayload.Arguments.Id), fulfillmentOrder!.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)),
					(typeof(FulfillmentOrderMovePayload.Arguments.NewLocationId), newLocationID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Location)))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);

		if (fulfillmentOrder.FulfillmentOrderLineItemsList?.Any() ?? false)
		{
			IEnumerable<FulfillmentOrderLineItemInput> fulfillmentLineInputs = Mapper
				.Map<IEnumerable<FulfillmentOrderLineItemInput>>(fulfillmentOrder.FulfillmentOrderLineItemsList);
			queryOptions.WithQueryArguments((typeof(FulfillmentOrderMovePayload.Arguments.Input), fulfillmentLineInputs));
		}

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentOrderMovePayload), GraphQLQueryType.Mutation, queryOptions);
		FulfillmentOrderMutation response = await MutationAsync<FulfillmentOrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentOrderMovePayload?.UserErrors);

		return (response?.FulfillmentOrderMovePayload?.OriginalFulfillmentOrder, response?.FulfillmentOrderMovePayload?.MovedFulfillmentOrder);
	}

	///<inheritdoc/>
	/// <exception cref="ArgumentException">Thrown when <paramref name="fulfillmentOrderID"/> is <c>null</c> or an empty string.</exception>
	public async Task<FulfillmentOrderGQL?> ReleaseHoldFulfillmentOrderAsync(
		string fulfillmentOrderID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(fulfillmentOrderID)) throw new ArgumentException(nameof(fulfillmentOrderID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
					(typeof(FulfillmentOrderReleaseHoldPayload.Arguments.Id), fulfillmentOrderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.FulfillmentOrder)))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentOrderReleaseHoldPayload), GraphQLQueryType.Mutation, queryOptions);
		FulfillmentOrderMutation response = await MutationAsync<FulfillmentOrderMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentOrderReleaseHoldPayload?.UserErrors);

		return response?.FulfillmentOrderReleaseHoldPayload?.FulfillmentOrder;
	}
}
