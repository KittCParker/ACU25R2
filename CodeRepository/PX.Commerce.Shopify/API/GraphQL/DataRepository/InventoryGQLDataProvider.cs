#nullable enable

using AutoMapper;
using PX.Commerce.Core;
using PX.Commerce.Shopify.API.REST;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <inheritdoc />
public class InventoryGQLDataProviderFactory : ISPGraphQLDataProviderFactory<IInventoryGQLDataProvider>
{
	/// <inheritdoc />
	public IInventoryGQLDataProvider GetProvider(IGraphQLAPIClient graphQLAPIService, IMapper mapper)
	{
		return new InventoryGQLDataProvider(graphQLAPIService, mapper);
	}
}

/// <summary>
/// Performs data operations with inventory through Shopify's GraphQL API.
/// </summary>
public class InventoryGQLDataProvider : SPGraphQLDataProvider, IInventoryGQLDataProvider
{
	/// <summary>
	/// Creates a new instance of the <see cref="InventoryGQLDataProvider"/> that uses the specified GraphQLAPIService.
	/// </summary>
	/// <param name="graphQLAPIClient">The graphQL API client.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public InventoryGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc />
	public async Task<LocationGQL> GetLocationByIdAsync(string locationId, CancellationToken cancellationToken = default)
	{
		Dictionary<Type, object> variables = new()
		{
			{ typeof(QueryArgument.ID<LocationGQL>), locationId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Location) }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(LocationGQL), GraphQLQueryType.Node, variables, true, false);

		return await GetSingleAsync<LocationGQL, LocationResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc/>
	public virtual async IAsyncEnumerable<LocationGQL> GetAllActiveInventoryLocationsAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		IGQLFilter filter,
		[EnumeratorCancellation] CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly)
	{
		await foreach (LocationGQL item in GetInventoryLocationsAsync(graphQLQueryConfig, filter, false, cancellationToken, specifiedFieldsOnly))
			yield return item;
	}

	/// <inheritdoc/>
	public virtual async IAsyncEnumerable<LocationGQL> GetInventoryLocationsAsync([EnumeratorCancellation]CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
	{
		await foreach(LocationGQL item in GetInventoryLocationsAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, true, cancellationToken, specifiedFieldsOnly))
			yield return item;
	}

	/// <inheritdoc/>
	public virtual async IAsyncEnumerable<LocationGQL> GetInventoryLocationsAsync(GraphQLQueryBuilderConfig graphQLQueryConfig, IGQLFilter filter, bool includeInactiveLocation = false, [EnumeratorCancellation] CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
	{
		Dictionary<Type, object> variables = new()
		{
			{ typeof(QueryArgument.First<LocationGQL>), DefaultPageSize},
			{ typeof(QueryArgument.After<LocationGQL>), null!},
			{ typeof(LocationGQL.Arguments.IncludeInactive), includeInactiveLocation}
		};

		if (filter != null)
			variables[typeof(QueryArgument.Query<LocationGQL>)] = filter.GetQuery();

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(
			typeOfQueryObject: typeof(LocationGQL),
			queryType: GraphQLQueryType.Connection,
			variables: variables,
			graphQLQueryConfig: graphQLQueryConfig,
			includedFieldsOnly: specifiedFieldsOnly);

		IAsyncEnumerable<LocationGQL> activeLocations =
			GetEntitiesDataAsync<LocationGQL, LocationsResponseData, LocationsResponse>(queryInfo, cancellationToken);

		await foreach (LocationGQL fetchedLocation in activeLocations ?? AsyncEnumerable.Empty<LocationGQL>())
			yield return fetchedLocation;
	}

	/// <inheritdoc/>
	public virtual async Task<InventoryAdjustmentGroupGQL?> SetInventoryQuantities(InventoryLevelGQL inventory, CancellationToken cancellationToken = default)
	{
		if (inventory?.Quantities?.Any() != true)
			throw new ArgumentNullException(nameof(inventory));

		InventorySetQuantitiesInput inventorySetQuantitiesInput = this.Mapper.Map<InventorySetQuantitiesInput>(inventory);
		Dictionary<Type, object> variables = new() { { typeof(InventorySetQuantitiesPayload.Arguments.Input), inventorySetQuantitiesInput } };

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(InventorySetQuantitiesPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<InventoryMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.InventorySetQuantitiesPayload?.UserErrors);

		return response.InventorySetQuantitiesPayload?.InventoryAdjustmentGroup;
	}

	/// <inheritdoc/>
	public async Task<InventoryItemGQL?> UpdateInventoryItem(InventoryItemGQL inventoryItem, CancellationToken cancellationToken = default)
	{
		if (inventoryItem is null)
			throw new ArgumentNullException(nameof(inventoryItem));

		InventoryItemInput inventoryItemInput = this.Mapper.Map<InventoryItemInput>(inventoryItem);

		Dictionary<Type, object> variables = new()
		{
			{ typeof(InventoryItemUpdatePayload.Arguments.ID), inventoryItem.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.InventoryItem) },
			{ typeof(InventoryItemUpdatePayload.Arguments.Input), inventoryItemInput }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(InventoryItemUpdatePayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<InventoryMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.InventoryItemUpdatePayload?.UserErrors);

		return response.InventoryItemUpdatePayload?.InventoryItem;
	}

	/// <inheritdoc/>
	public async Task<InventoryItemGQL?> ActivateInventoryBulkToggle(string inventoryItemId, IEnumerable<InventoryBulkToggleActivationInput> bulkActivationInput, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(inventoryItemId))
			throw new ArgumentNullException(nameof(inventoryItemId));

		if (bulkActivationInput?.Any() != true)
			throw new ArgumentNullException(nameof(bulkActivationInput));

		Dictionary<Type, object> variables = new()
		{
			{ typeof(InventoryBulkToggleActivationPayload.Arguments.InventoryItemId), inventoryItemId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.InventoryItem) },
			{ typeof(InventoryBulkToggleActivationPayload.Arguments.InventoryItemUpdates), bulkActivationInput }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(InventoryBulkToggleActivationPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<InventoryMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.InventoryBulkToggleActivationPayload?.UserErrors);

		return response.InventoryBulkToggleActivationPayload?.InventoryItem;
	}
}
