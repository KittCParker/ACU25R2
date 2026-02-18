using AutoMapper;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Performs data operations with PriceList through Shopify's GraphQL API
	/// </summary>
	public class PriceListGQLDataProvider : SPGraphQLDataProvider, IPriceListDataGQLProvider
	{

		/// <summary>
		/// Creates a new instance of the PriceListDataGraphQLProvider that uses the specified GraphQLAPIService.
		/// </summary>
		/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
		/// <param name="mapper">The AutoMapper instance.</param>
		public PriceListGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
		{
		}

		/// <inheritdoc />
		public virtual async Task<CompanyLocationCatalogGQL> CreateCatalog(CatalogCreateInput catalogInput, CancellationToken cancellationToken = default)
		{
			List<string> exceedingCompaniesIds = new();

			if (catalogInput?.Context?.CompanyLocationIds.Any() == true)
				catalogInput.Context.CompanyLocationIds = AdjustListLength(catalogInput.Context.CompanyLocationIds, out exceedingCompaniesIds);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(CatalogCreatePayload.Arguments.Input), catalogInput }
			};

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CatalogCreatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.CatalogCreate?.UserErrors);

			if (exceedingCompaniesIds.Any())
			{
				return await UpdateRemainingCompanyLocations(response?.CatalogCreate?.Catalog?.Id, exceedingCompaniesIds, cancellationToken);
			}

			return response?.CatalogCreate?.Catalog;
		}

		/// <inheritdoc />
		public virtual async Task<CompanyLocationCatalogGQL> UpdateCatalog(string catalogId, CatalogUpdateInput catalogInput, CancellationToken cancellationToken = default)
		{
			List<string> exceedingCompaniesIds = new();

			if (catalogInput?.Context?.CompanyLocationIds.Any() == true)
				catalogInput.Context.CompanyLocationIds = AdjustListLength(catalogInput.Context.CompanyLocationIds, out exceedingCompaniesIds);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(CatalogUpdatePayload.Arguments.Id), catalogId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocationCatalog)},
				{ typeof(CatalogUpdatePayload.Arguments.Input), catalogInput}
			};
			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CatalogUpdatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.CatalogUpdate?.UserErrors);

			if (exceedingCompaniesIds.Any())
			{
				return await UpdateRemainingCompanyLocations(catalogId, exceedingCompaniesIds, cancellationToken);
			}

			return response?.CatalogUpdate?.Catalog;
		}

		/// <inheritdoc />
		public virtual async Task<string> DeleteCatalog(string catalogId, bool deleteDependentResources = true, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(CatalogDeletePayload.Arguments.Id), catalogId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocationCatalog)},
				{ typeof(CatalogDeletePayload.Arguments.DeleteDependentResources), deleteDependentResources}
			};
			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CatalogDeletePayload), GraphQLQueryType.Mutation, variables, true);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.CatalogDelete?.UserErrors);

			return response?.CatalogDelete?.DeletedId;
		}

		/// <inheritdoc />
		public virtual async Task<PublicationGQL> CreatePublication(PublicationCreateInput publicationInput, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(PublicationCreatePayload.Arguments.Input), publicationInput }
			};

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PublicationCreatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PublicationCreate?.UserErrors);

			return response?.PublicationCreate?.Publication;
		}


		/// <inheritdoc />
		public async Task<PublicationGQL> UpdatePublication(
			string publicationId,
			List<string> publishablesToAdd,
			List<string> publishablesToRemove,
			CancellationToken cancellationToken = default)
		{
			PublicationGQL returnValue = null;

			while (publishablesToAdd.Count > 0 || publishablesToRemove.Count > 0)
			{
				var itemsToAdd = AdjustListLength(publishablesToAdd, out publishablesToAdd, PublicationUpdateInput.MaxNumberToAdd);
				var itemsToRemove = AdjustListLength(publishablesToRemove, out publishablesToRemove, PublicationUpdateInput.MaxNumberToRemove);

				var input = new PublicationUpdateInput
				{
					PublishablesToAdd = itemsToAdd.ToArray(),
					PublishablesToRemove = itemsToRemove.ToArray()
				};

				var variables = new Dictionary<Type, object>
				{
					{
						typeof(PublicationUpdatePayload.Arguments.Id),
						publicationId.ConvertIdToGid((ShopifyGraphQLConstants.Objects.Publication))
					},
					{ typeof(PublicationUpdatePayload.Arguments.Input), input }
				};

				var querybuilder = new GraphQLQueryBuilder();
				GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PublicationUpdatePayload),
					GraphQLQueryType.Mutation, variables, true);

				var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
				CheckIfHaveErrors(response?.PriceListUpdate?.UserErrors);

				returnValue = response?.PublicationUpdate?.Publication;
			}

			return returnValue;
		}

		/// <inheritdoc />
		public virtual async Task<PriceListGQL> CreatePriceList(PriceListCreateInput priceListInput, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(PriceListCreatePayload.Arguments.Input), priceListInput }
			};

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PriceListCreatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PriceListCreate?.UserErrors);

			return response?.PriceListCreate?.PriceList;
		}

		/// <inheritdoc />
		public virtual async Task<PriceListGQL> UpdatePriceList(string priceListId, PriceListUpdateInput priceListInput, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(PriceListUpdatePayload.Arguments.Id), priceListId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.PriceList)},
				{ typeof(PriceListUpdatePayload.Arguments.Input), priceListInput}
			};
			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PriceListUpdatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PriceListUpdate?.UserErrors);

			return response?.PriceListUpdate?.PriceList;
		}

		/// <inheritdoc />
		public virtual async Task<string> DeletePriceList(string priceListId, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(PriceListDeletePayload.Arguments.Id), priceListId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.PriceList)}
			};
			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PriceListDeletePayload), GraphQLQueryType.Mutation, variables, true);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PriceListDelete?.UserErrors);

			return response?.PriceListDelete?.DeletedId;
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<ProductVariantGQL>> UpdateQuantityPricingByVariant(string priceListID, QuantityPricingByVariantUpdateInput quantityPricingByVariantUpdateInput,
			CancellationToken cancellationToken = default)
		{
			List<ProductVariantGQL> finalResponse = null;

			while (quantityPricingByVariantUpdateInput.QuantityRulesToAdd.Any() || quantityPricingByVariantUpdateInput.QuantityRulesToDeleteByVariantId.Any()
				 || quantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd.Any() || quantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete.Any()
				 || quantityPricingByVariantUpdateInput.PricesToDeleteByVariantId.Any() || quantityPricingByVariantUpdateInput.PricesToAdd.Any())
			{
				quantityPricingByVariantUpdateInput.QuantityRulesToAdd = AdjustListLength(quantityPricingByVariantUpdateInput.QuantityRulesToAdd, out List<QuantityRuleInput> exceedingQuantityRulesToAdd);
				quantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd = AdjustListLength(quantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd, out List<QuantityPriceBreakInput> exceedingQuantityPriceBreaksToAdd);
				quantityPricingByVariantUpdateInput.PricesToAdd = AdjustListLength(quantityPricingByVariantUpdateInput.PricesToAdd, out List<PriceListPriceInput> exceedingPricesToAdd);
				quantityPricingByVariantUpdateInput.QuantityRulesToDeleteByVariantId = AdjustListLength(quantityPricingByVariantUpdateInput.QuantityRulesToDeleteByVariantId, out List<string> exceedingQuantityRulesToDeleteByVariantId);
				quantityPricingByVariantUpdateInput.PricesToDeleteByVariantId = AdjustListLength(quantityPricingByVariantUpdateInput.PricesToDeleteByVariantId, out List<string> exceedingPricesToDeleteByVariantId);
				quantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete = AdjustListLength(quantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete, out List<string> exceedingQuantityPriceBreaksToDelete);

				Dictionary<Type, object> variables = new()
					{
						{ typeof(QuantityPricingByVariantUpdatePayload.Arguments.PriceListId), priceListID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.PriceList)},
						{ typeof(QuantityPricingByVariantUpdatePayload.Arguments.Input), quantityPricingByVariantUpdateInput}
					};

				var querybuilder = new GraphQLQueryBuilder();
				GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(QuantityPricingByVariantUpdatePayload), GraphQLQueryType.Mutation, variables, true, false);

				var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
				CheckIfHaveErrors(response?.QuantityPricingByVariantUpdate?.UserErrors);

				if (finalResponse == null)
				{
					finalResponse = response?.QuantityPricingByVariantUpdate?.ProductVariants;
				}
				else
				{
					finalResponse.AddRange(response?.QuantityPricingByVariantUpdate?.ProductVariants ?? Enumerable.Empty<ProductVariantGQL>());
				}

				quantityPricingByVariantUpdateInput.QuantityRulesToAdd = exceedingQuantityRulesToAdd;
				quantityPricingByVariantUpdateInput.PricesToAdd = exceedingPricesToAdd;
				quantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd = exceedingQuantityPriceBreaksToAdd;
				quantityPricingByVariantUpdateInput.PricesToDeleteByVariantId = exceedingPricesToDeleteByVariantId;
				quantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete = exceedingQuantityPriceBreaksToDelete;
				quantityPricingByVariantUpdateInput.QuantityRulesToDeleteByVariantId = exceedingQuantityRulesToDeleteByVariantId;
			}

			return finalResponse;
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<CompanyLocationCatalogGQL>> GetCatalogs(IGQLFilter filter, bool includedSubFields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<CompanyLocationCatalogGQL>), includedSubFields ? DefaultFetchBulkSizeWithSubfields : DefaultFetchBulkSize},
				{ typeof(QueryArgument.After<CompanyLocationCatalogGQL>), null}
			};

			if (filter != null)
				variables[typeof(QueryArgument.Query<CompanyLocationCatalogGQL>)] = filter.GetQuery();

			var queryBuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(CompanyLocationCatalogGQL), GraphQLQueryType.Connection, variables, includedSubFields, false, specifiedFieldsOnly);

			return await GetAllAsync<CompanyLocationCatalogGQL, CatalogsResponseData, CatalogsResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<PriceListGQL>> GetPriceLists(IGQLFilter filter, bool includedSubFields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<PriceListGQL>), includedSubFields ? DefaultFetchBulkSizeWithSubfields : DefaultFetchBulkSize},
				{ typeof(QueryArgument.After<PriceListGQL>), null}
			};

			if (filter != null)
				variables[typeof(QueryArgument.Query<PriceListGQL>)] = filter.GetQuery();

			var queryBuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(PriceListGQL), GraphQLQueryType.Connection, variables, includedSubFields, false, specifiedFieldsOnly);

			return await GetAllAsync<PriceListGQL, PriceListsResponseData, PriceListsResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		public virtual async Task<CompanyLocationCatalogGQL> GetCatalogByID(string id, bool withSubFields = true, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.ID<CompanyLocationCatalogGQL>), id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocationCatalog)}
			};

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CompanyLocationCatalogGQL), GraphQLQueryType.Node, variables, withSubFields, false, specifiedFieldsOnly);

			return await GetSingleAsync<CompanyLocationCatalogGQL, CatalogResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		public virtual async Task<PriceListGQL> GetPriceListByID(string id, bool withSubFields = true, bool withSubConnections = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.ID<PriceListGQL>), id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.PriceList)}
			};
			if (withSubConnections)
			{
				variables[typeof(PriceListPriceGQL.Arguments.OriginType)] = PriceListPriceOriginTypeGQL.Fixed;
				variables[typeof(QueryArgument.First<PriceListPriceGQL>)] = DefaultPageSize;
				variables[typeof(QueryArgument.After<PriceListPriceGQL>)] = null;
				variables[typeof(QueryArgument.First<QuantityPriceBreakGQL>)] = DefaultPageSize;
				variables[typeof(QueryArgument.After<QuantityPriceBreakGQL>)] = null;
				variables[typeof(QuantityRulesGQL.Arguments.OriginType)] = QuantityRuleOriginType.Fixed;
				variables[typeof(QueryArgument.First<QuantityRulesGQL>)] = DefaultPageSize;
				variables[typeof(QueryArgument.After<QuantityRulesGQL>)] = null;
			}

			var querybuilder = new GraphQLQueryBuilder(2, 2, 3);
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(PriceListGQL), GraphQLQueryType.Node, variables, withSubFields, withSubConnections, specifiedFieldsOnly);

			return await GetSingleWithSubConnectionsAsync<PriceListGQL, PriceListResponse>(queryInfo, cancellationToken, nameof(PriceListGQL.Prices), nameof(PriceListPriceGQL.QuantityPriceBreaks), nameof(PriceListGQL.QuantityRules));
		}

		/// <inheritdoc />
		public virtual async Task<PublicationGQL> GetPublicationById(string id, bool withSubFields = true, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.ID<PublicationGQL>), id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Publication)},
				{ typeof(QueryArgument.First<ProductDataGQL>), DefaultFetchBulkSize},
				{ typeof(QueryArgument.After<ProductDataGQL>), null},
			};

			var querybuilder = new GraphQLQueryBuilder(2, 2, 3);
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(
				typeof(PublicationGQL), GraphQLQueryType.Node,
				variables, withSubFields, true, specifiedFieldsOnly);

			return await GetSingleWithSubConnectionsAsync<PublicationGQL, PublicationResponse>(
				queryInfo, cancellationToken,
				nameof(PublicationGQL.ProductsConnection));
		}

		/// <inheritdoc />
		public virtual async Task<ShopGQL> GetShop(CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<CurrencySettingGQL>), MaxPageSize},
				{ typeof(QueryArgument.After<CurrencySettingGQL>), null}
			};

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(ShopGQL), GraphQLQueryType.Node, variables, true, true, specifiedFieldsOnly);

			return await GetSingleAsync<ShopGQL, CurrencySettingGQL, ShopGQLResponse>(queryInfo, nameof(ShopGQL.CurrencySettings), cancellationToken);
		}

		/// <inheritdoc />
		public virtual async Task<CompanyLocationCatalogGQL> UpdateCatalogContext(string catalogId, CatalogContextInput contextToAdd = null, CatalogContextInput contextToRemove = null, CancellationToken cancellationToken = default)
		{
			if (catalogId == null || (contextToAdd == null && contextToRemove == null)) return null;

			var variables = new Dictionary<Type, object>
			{
				{ typeof(CatalogContextUpdatePayload.Arguments.CatalogId), catalogId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocationCatalog)},
			};

			if (contextToAdd != null)
				variables.Add(typeof(CatalogContextUpdatePayload.Arguments.ContextsToAdd), contextToAdd);
			if (contextToRemove != null)
				variables.Add(typeof(CatalogContextUpdatePayload.Arguments.ContextsToRemove), contextToRemove);

			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CatalogContextUpdatePayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PriceListMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.CatalogContextUpdate?.UserErrors);

			return response?.CatalogContextUpdate?.Catalog;
		}

		/// <summary>
		/// In GraphQl there is a limited number of elements allowed, and because of that it is not possible to synchronize all companies locations at once.
		/// This method intends to update the price list with the remaining company locations.
		/// </summary>
		/// <param name="catalogId"></param>
		/// <param name="locationIdsToAdd"></param>
		/// <param name="cancellationToken"></param>
		public virtual async Task<CompanyLocationCatalogGQL> UpdateRemainingCompanyLocations(string catalogId, IEnumerable<string> locationIdsToAdd, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(catalogId) || locationIdsToAdd?.Any() != true) return null;

			int maxInputSize = GetMaxInputSize();
			CompanyLocationCatalogGQL response = null;

			for (int i = 0; i < locationIdsToAdd.Count(); i += maxInputSize)
			{
				CatalogContextInput catalogUpdateInputToAdd = new() { CompanyLocationIds = locationIdsToAdd.Skip(i).Take(maxInputSize).ToList() };
				response = await UpdateCatalogContext(catalogId, catalogUpdateInputToAdd, null, cancellationToken);
			}

			return response;
		}

		/// <inheritdoc />
		public async Task<IEnumerable<PublicationGQL>> GetPublicationsAsync(GraphQLQueryBuilderConfig queryConfig = GraphQLQueryBuilderConfig.Default, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<PublicationGQL>), DefaultPageSize},
				{ typeof(QueryArgument.After<PublicationGQL>), null}
			};

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(PublicationGQL), GraphQLQueryType.Connection, variables, queryConfig, specifiedFieldsOnly);

			return await GetAllAsync<PublicationGQL, PublicationsGQLResponseData, PublicationsGQLResponse>(queryInfo, cancellationToken);
		}
	}
}
