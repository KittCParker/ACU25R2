#nullable enable

using PX.Commerce.Core;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Performs data operations with fulfillments through Shopify's GraphQL API.
/// </summary>
public class FulfillmentGQLDataProvider : SPGraphQLDataProvider, IFulfillmentGQLDataProvider
{
	/// <summary>
	/// Creates a new instance of the <see cref="FulfillmentGQLDataProvider"/> that uses the specified GraphQLAPIService.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public FulfillmentGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc/>
	/// <exception cref="ArgumentException">Thrown when <paramref name="fulfillmentID"/> is <c>null</c> or an empty string.</exception>
	public async Task<FulfillmentGQL?> CancelFulfillmentByIDAsync(string fulfillmentID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(fulfillmentID))
			throw new ArgumentException(nameof(fulfillmentID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments((typeof(FulfillmentCancelPayload.Arguments.Id), fulfillmentID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Fulfillment)))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentCancelPayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<FulfillmentMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentCancelPayload?.UserErrors);

		return response?.FulfillmentCancelPayload?.Fulfillment;
	}

	/// <inheritdoc/>
	public async Task<FulfillmentGQL?> CreateFulfillmentAsync(FulfillmentGQL fulfillmentGQL, CancellationToken cancellationToken = default)
		=> await CreateFulfillmentAsync(fulfillmentGQL, null, cancellationToken);

	/// <inheritdoc/>
	/// <exception cref="ArgumentException">Thrown when <paramref name="fulfillmentGQL"/> is <c>null</c>.</exception>
	public async Task<FulfillmentGQL?> CreateFulfillmentAsync(FulfillmentGQL fulfillmentGQL, string? message, CancellationToken cancellationToken = default)
	{
		if (fulfillmentGQL == null)
			throw new ArgumentException(nameof(fulfillmentGQL));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(FulfillmentCreatePayload.Arguments.Input), Mapper.Map<FulfillmentInput>(fulfillmentGQL)),
				(typeof(FulfillmentCreatePayload.Arguments.Message), message!))
			.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentCreatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<FulfillmentMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentCreatePayload?.UserErrors);

		return response?.FulfillmentCreatePayload?.Fulfillment;
	}

	/// <inheritdoc/>
	public async Task<FulfillmentGQL?> GetFulfillmentByIDAsync(string fulfillmentID, CancellationToken cancellationToken = default)
			=> await GetFulfillmentByIDAsync(fulfillmentID, GraphQLQueryBuilderConfig.Default, cancellationToken);

	/// <inheritdoc/>
	public async Task<FulfillmentGQL?> GetFulfillmentByIDAsync(string fulfillmentID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments((typeof(QueryArgument.ID<FulfillmentGQL>), fulfillmentID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Fulfillment)))
			.WithQueryBuilderConfigSetting(graphQLQueryConfig);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentGQL), GraphQLQueryType.Node, queryOptions);

		return await GetSingleAsync<FulfillmentGQL, FulfillmentGQLResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc/>
	/// <exception cref="ArgumentException">
	/// Thrown when <paramref name="fulfillmentGQL"/> and <paramref name="fulfillmentID"/> are <c>null</c> or an empty string.</exception>
	public async Task<FulfillmentGQL?> UpdateFulfillmentTrackingInfoAsync(
		string fulfillmentID,
		FulfillmentGQL fulfillmentGQL,
		bool? notifyCustomer,
		CancellationToken cancellationToken = default)
	{
		if (fulfillmentGQL == null)
			throw new ArgumentException(nameof(fulfillmentGQL));

		if (string.IsNullOrWhiteSpace(fulfillmentID))
			throw new ArgumentException(nameof(fulfillmentID));

		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
			.CreateOptions()
			.WithQueryArguments(
				(typeof(FulfillmentTrackingInfoUpdatePayload.Arguments.FulfillmentId), fulfillmentID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Fulfillment)),
				(typeof(FulfillmentTrackingInfoUpdatePayload.Arguments.NotifyCustomer), notifyCustomer!),
				(typeof(FulfillmentTrackingInfoUpdatePayload.Arguments.TrackingInfoInput), Mapper.Map<FulfillmentTrackingInput>(fulfillmentGQL.TrackingInfo.FirstOrDefault())))
			.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections);

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(FulfillmentTrackingInfoUpdatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<FulfillmentMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.FulfillmentTrackingInfoUpdatePayload?.UserErrors);

		return response?.FulfillmentTrackingInfoUpdatePayload?.Fulfillment;
	}

	///<inheritdoc/>
	public async IAsyncEnumerable<DeliveryProfileGQL> GetDeliveryProfileGQLAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		[EnumeratorCancellation] CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly)
	{
		const int deliveryProfileZoneConnectionDepth = 4;
		const int deliveryProfileZoneObjectDepth = 8;
		Dictionary<Type, object> variables = new()
		{
			{ typeof(QueryArgument.First<DeliveryProfileGQL>), DefaultPageSize },
			{ typeof(QueryArgument.After<DeliveryProfileGQL>), null!},
			{ typeof(QueryArgument.First<DeliveryLocationGroupZoneGQL>), DefaultPageSize},
			{ typeof(QueryArgument.After<DeliveryLocationGroupZoneGQL>), null!},
		};

		GraphQLQueryBuilder queryBuilder = new()
		{
			ConnectionPathDepth = deliveryProfileZoneConnectionDepth,
			ObjectPathDepth = deliveryProfileZoneObjectDepth,
		};

		GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(
			typeof(DeliveryProfileGQL),
			GraphQLQueryType.Connection,
			variables,
			graphQLQueryConfig,
			specifiedFieldsOnly);

		IAsyncEnumerable<DeliveryProfileGQL> deliveryProfiles =
			GetEntitiesDataAsync<DeliveryProfileGQL, DeliveryProfilesGQLResponseData, DeliveryProfileGQLResponse>(queryInfo, cancellationToken);

		await foreach (DeliveryProfileGQL deliveryProfile in deliveryProfiles ?? AsyncEnumerable.Empty<DeliveryProfileGQL>())
			yield return deliveryProfile;
	}
}
