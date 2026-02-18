using AutoMapper;
using PX.Commerce.Core;
using PX.Objects.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <inheritdoc />
	public class ProductGQLDataProviderFactory : ISPGraphQLDataProviderFactory<ProductGQLDataProvider>
	{
		/// <inheritdoc />
		public ProductGQLDataProvider GetProvider(IGraphQLAPIClient graphQLAPIService, IMapper mapper) => new ProductGQLDataProvider(graphQLAPIService, mapper);
	}

	/// <summary>
	/// Performs data operations with product variants through Shopify's GraphQL API
	/// </summary>
	public class ProductGQLDataProvider : SPGraphQLDataProvider, IProductGQLDataProvider
	{
		/// <summary>
		/// Holds a constant value for the connection depth for the product query object.
		/// </summary>
		/// <remarks> The query should load 4 levels in depths:
		/// ProductDataGQL => ProductDataGQL.VariantsConnection => ProductVariantGQL.MetafieldsConnection.
		/// It looks like there are 2 levels but the object ProductVariantGQL => InventoryItemMeasurementGQL is not loaded with 2.
		/// And the InventoryItemMeasurementGQL => WeightGQL is not loaded for 3.
		/// </remarks>
		private const int ProductQueryConnectionDepth = 4;

		/// <summary>
		/// Holds a constant value for the object depth for the product query object.
		/// </summary>
		/// <remarks> The query should load 5 levels in depths:
		/// ProductDataGQL => ProductVariantGQL => InventoryItemGQL => InventoryItemMeasurementGQL => WeightGQL.
		/// </remarks>
		private const int ProductQueryObjectDepth = 5;

		/// <summary>
		/// Creates a new instance of the <see cref="ProductGQLDataProvider"/> that uses the specified <paramref name="graphQLAPIClient"/>.
		/// </summary>
		/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
		/// <param name="mapper">The AutoMapper instance.</param>
		public ProductGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
		{
		}

		/// <inheritdoc />
		public virtual async Task<IEnumerable<ProductVariantGQL>> GetProductVariantsAsync(IGQLFilter filter, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultPageSize},
				{ typeof(QueryArgument.After<ProductVariantGQL>), null},
			};

			if (filter != null)
				variables[typeof(QueryArgument.Query<ProductVariantGQL>)] = filter.GetQuery();

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductVariantGQL), GraphQLQueryType.Connection, variables, true, true, specifiedFieldsOnly);

			return await GetAllAsync<ProductVariantGQL, ProductVariantsGQLResponseData, ProductVariantsGQLResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> CreateProductVariantsBulkAsync(ProductDataGQL productWithVariantData, CancellationToken cancellationToken = default)
		{
			if (productWithVariantData is null)
				throw new ArgumentNullException(nameof(productWithVariantData));

			if (string.IsNullOrWhiteSpace(productWithVariantData.Id))
				throw new ArgumentNullException(nameof(productWithVariantData.Id));

			if (!productWithVariantData.HasVariants)
				return null;

			IEnumerable<ProductVariantsBulkInput> productVariantsToCreate = this.Mapper.Map<IEnumerable<ProductVariantsBulkInput>>(productWithVariantData)
				.Where(productVariant => string.IsNullOrWhiteSpace(productVariant.Id));

			if (productVariantsToCreate.IsEmpty())
				return null;

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductVariantsBulkCreatePayload.Arguments.ProductId), productWithVariantData.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
				{ typeof(ProductVariantsBulkCreatePayload.Arguments.Variants), productVariantsToCreate },
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null },
				{ typeof(QueryArgument.First<MediaGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<MediaGQL>), null },
				{ typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<MetafieldGQL>), null }
			};

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductVariantsBulkCreatePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductVariantsBulkMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.ProductVariantsBulkCreatePayload?.UserErrors);

			return response.ProductVariantsBulkCreatePayload?.Product;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> UpdateProductVariantsBulkAsync(ProductDataGQL productWithVariantData, CancellationToken cancellationToken = default)
		{
			if (productWithVariantData is null)
				throw new ArgumentNullException(nameof(productWithVariantData));

			if (string.IsNullOrWhiteSpace(productWithVariantData.Id))
				throw new ArgumentNullException(nameof(productWithVariantData.Id));

			if (!productWithVariantData.HasVariants)
				throw new ArgumentNullException(nameof(productWithVariantData.Variants));

			IEnumerable<ProductVariantsBulkInput> productVariantsToUpdate = this.Mapper.Map<IEnumerable<ProductVariantsBulkInput>>(productWithVariantData)
				.Where(productVariant => !string.IsNullOrWhiteSpace(productVariant.Id));

			if (!productVariantsToUpdate.Any())
				return null;

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductVariantsBulkUpdatePayload.Arguments.ProductId), productWithVariantData.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
				{ typeof(ProductVariantsBulkUpdatePayload.Arguments.Variants), productVariantsToUpdate }
			};

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};
			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductVariantsBulkUpdatePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductVariantsBulkMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductVariantsBulkUpdatePayload?.UserErrors);

			ProductDataGQL productDataGQLFinal = response.ProductVariantsBulkUpdatePayload?.Product;
			productDataGQLFinal.Variants.AddRange(response.ProductVariantsBulkUpdatePayload?.ProductVariants);

			return productDataGQLFinal;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> UpdateProductVariantInventoryBulkAsync(string productId, List<ProductVariantsBulkInput> variantsBulkInputs, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			if (variantsBulkInputs is null)
				throw new ArgumentNullException(nameof(variantsBulkInputs));

			ProductDataGQL finalResponse = null;

			while (variantsBulkInputs.Any())
			{
				variantsBulkInputs = AdjustListLength(variantsBulkInputs, out List<ProductVariantsBulkInput> exceedingVariantsBulkInputs);
				var variables = new Dictionary<Type, object>
				{
					{ typeof(ProductVariantsBulkUpdatePayload.Arguments.AllowPartialUpdates), true },
					{ typeof(ProductVariantsBulkUpdatePayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
					{ typeof(ProductVariantsBulkUpdatePayload.Arguments.Variants), variantsBulkInputs }
				};
				GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductVariantsBulkUpdatePayload), GraphQLQueryType.Mutation, variables, true, true);

				var response = await MutationAsync<ProductVariantsBulkMutation>(queryInfo, cancellationToken);
				CheckIfHaveErrors(response?.ProductVariantsBulkUpdatePayload?.UserErrors);

				if (finalResponse == null)
				{
					finalResponse = response?.ProductVariantsBulkUpdatePayload?.Product;
					finalResponse.Variants = response?.ProductVariantsBulkUpdatePayload?.ProductVariants?.ToList();
				}
				else if(response?.ProductVariantsBulkUpdatePayload?.ProductVariants?.Any() == true)
				{
					finalResponse.VariantsConnection.Nodes.AddRange(response?.ProductVariantsBulkUpdatePayload?.ProductVariants);
				}

				variantsBulkInputs = exceedingVariantsBulkInputs;
			}

			return finalResponse;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> DeleteProductVariantsBulkAsync(string productId, IEnumerable<string> productVariantIds, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			if (productVariantIds is null || productVariantIds.IsEmpty())
				return null;

			productVariantIds = productVariantIds.Where(variantId => !string.IsNullOrWhiteSpace(variantId));

			if (productVariantIds.IsEmpty())
				return null;

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductVariantsBulkDeletePayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
				{ typeof(ProductVariantsBulkDeletePayload.Arguments.VariantsIds), productVariantIds.Select(variantId => variantId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.ProductVariant)) }
			};
			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductVariantsBulkDeletePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductVariantsBulkMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductVariantsBulkDeletePayload?.UserErrors);

			return response.ProductVariantsBulkDeletePayload?.Product;
		}

		/// <inheritdoc />
		public async IAsyncEnumerable<ProductDataGQL> GetProductsAsync(
			IGQLFilter filter,
			int? pageSizeForConnections = null,
			[EnumeratorCancellation] CancellationToken cancellationToken = default,
			params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<ProductDataGQL>), DefaultFetchBulkSize},
				{ typeof(QueryArgument.After<ProductDataGQL>), null},
				{ typeof(QueryArgument.First<ProductVariantGQL>), pageSizeForConnections ?? DefaultPageSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null },
			};

			if (filter != null)
				variables[typeof(QueryArgument.Query<ProductDataGQL>)] = filter.GetQuery();

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductDataGQL), GraphQLQueryType.Connection, variables, true, true, specifiedFieldsOnly);

			IAsyncEnumerable<ProductDataGQL> products = GetEntitiesDataAsync<ProductDataGQL, ProductsGQLResponseData, ProductsGQLResponse>(queryInfo, cancellationToken);

			await foreach (ProductDataGQL product in products ?? AsyncEnumerable.Empty<ProductDataGQL>())
				yield return product;
		}

		/// <inheritdoc />
		public async IAsyncEnumerable<ProductDataGQL> GetProductsAsync(
			IGQLFilter filter,
			[EnumeratorCancellation] CancellationToken cancellationToken = default,
			params string[] specifiedFieldsOnly)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<ProductDataGQL>), DefaultFetchBulkSize},
				{ typeof(QueryArgument.After<ProductDataGQL>), null}
			};

			if (filter != null)
				variables[typeof(QueryArgument.Query<ProductDataGQL>)] = filter.GetQuery();

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductDataGQL), GraphQLQueryType.Connection, variables, true, true, specifiedFieldsOnly);

			IAsyncEnumerable<ProductDataGQL> products = GetEntitiesDataAsync<ProductDataGQL, ProductsGQLResponseData, ProductsGQLResponse>(queryInfo, cancellationToken);

			await foreach (ProductDataGQL product in products ?? AsyncEnumerable.Empty<ProductDataGQL>())
				yield return product;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> GetProductByIdAsync(string productId, bool includeMetafields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly)
		{
			if (string.IsNullOrWhiteSpace(productId))
				return null;

			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.ID<ProductDataGQL>), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null }
			};

			var subConnections = new List<string>
			{
				nameof(ProductDataGQL.VariantsConnection),
			};

			if (includeMetafields)
			{
				variables.Add(typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize);
				variables.Add(typeof(QueryArgument.After<MetafieldGQL>), null);
				subConnections.Add(nameof(ProductDataGQL.MetafieldsConnection));
			}

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductDataGQL), GraphQLQueryType.Node, variables, true, true);

			ProductDataGQL product = await GetSingleWithSubConnectionsAsync<ProductDataGQL, ProductGQLResponse>(queryInfo, cancellationToken, subConnections.ToArray());

			if (product is null)
				return null;

			product.Medias = await GetProductMediaImages(product.Id, cancellationToken);

			return product;
		}

		/// <summary>
		/// Gets the product related medias with related metafields.
		/// </summary>
		/// <param name="productId">The product id the medias belong to.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>The list of medias with metafields.</returns>
		/// <exception cref="ArgumentNullException"></exception>
		public async Task<List<MediaGQL>> GetProductMediaImages(string productId, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.ID<ProductDataGQL>), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
				{ typeof(QueryArgument.First<MediaGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<MediaGQL>), null },
				{ typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<MetafieldGQL>), null}
			};

			string[] specifiedFields = [nameof(ProductDataGQL.Id),
			 "MediaConnection.Id", "MediaConnection.MediaContentType", "MediaConnection.Status", "MediaConnection.Image", "MediaConnection.MetafieldsConnection"];

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductDataGQL), GraphQLQueryType.Node, variables, GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections, specifiedFields);

			return (await GetSingleWithSubConnectionsAsync<ProductDataGQL, ProductGQLResponse>(queryInfo, cancellationToken))?.Medias;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> UpdateProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default)
		{
			if (product is null)
				throw new ArgumentNullException(nameof(product));

			ProductUpdateInput productUpdate = this.Mapper.Map<ProductUpdateInput>(product);
			IEnumerable<CreateMediaInput> productMediasToAdd = this.Mapper.Map<IEnumerable<CreateMediaInput>>(product);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductUpdatePayload.Arguments.Product), productUpdate },
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null }
			};

			if (productMediasToAdd?.Any() == true)
				variables.Add(typeof(ProductUpdatePayload.Arguments.Media), productMediasToAdd);

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductUpdatePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductUpdatePayload?.UserErrors);

			return product;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> CreateProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default)
		{
			if (product is null)
				throw new ArgumentNullException(nameof(product));

			ProductCreateInput productCreate = this.Mapper.Map<ProductCreateInput>(product);
			IEnumerable<CreateMediaInput> productMediasToAdd = this.Mapper.Map<IEnumerable<CreateMediaInput>>(product);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductCreatePayload.Arguments.Product), productCreate },
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null }
			};

			if (productMediasToAdd?.Any() == true)
				variables.Add(typeof(ProductCreatePayload.Arguments.Media), productMediasToAdd);

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductCreatePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductCreatePayload?.UserErrors);

			return response.ProductCreatePayload?.Product;
		}

		/// <inheritdoc />
		public async Task<string> DeleteProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default)
		{
			if (product is null)
				throw new ArgumentNullException(nameof(product));

			ProductDeleteInput productDelete = this.Mapper.Map<ProductDeleteInput>(product);

			var variables = new Dictionary<Type, object> { { typeof(ProductDeletePayload.Arguments.Input), productDelete } };

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductDeletePayload), GraphQLQueryType.Mutation, variables);

			var response = await MutationAsync<ProductMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductDeletePayload?.UserErrors);

			return response.ProductDeletePayload?.DeletedProductId;
		}

		/// <inheritdoc />
		public async Task<PublishableGQL> PublishProductAsync(string productId, IEnumerable<PublicationGQL> publications, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			if (publications is null || publications.IsEmpty())
				throw new ArgumentNullException(nameof(publications));

			IEnumerable<PublicationInput> publicationInputs = Mapper.Map<IEnumerable<PublicationInput>>(publications);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(PublishablePublishPayload.Arguments.Id), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product)},
				{ typeof(PublishablePublishPayload.Arguments.Input), publicationInputs},
			};

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(PublishablePublishPayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PublishableMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PublishablePublishPayload?.UserErrors);

			return response?.PublishablePublishPayload?.Publishable;
		}

		/// <inheritdoc />
		public async Task<PublishableGQL> UnpublishProductAsync(string productId, IEnumerable<PublicationGQL> publications, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			if (publications is null || publications.IsEmpty())
				throw new ArgumentNullException(nameof(publications));

			IEnumerable<PublicationInput> publicationInputs = Mapper.Map<IEnumerable<PublicationInput>>(publications);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(PublishableUnpublishPayload.Arguments.Id), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product)},
				{ typeof(PublishableUnpublishPayload.Arguments.Input), publicationInputs},
			};

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(PublishableUnpublishPayload), GraphQLQueryType.Mutation, variables, true, false);

			var response = await MutationAsync<PublishableMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response?.PublishableUnpublishPayload?.UserErrors);

			return response?.PublishableUnpublishPayload?.Publishable;
		}

		/// <inheritdoc />
		public async Task<ProductDataGQL> ProductSetAsync(ProductDataGQL product, CancellationToken cancellationToken = default)
		{
			if (product is null)
				throw new ArgumentNullException(nameof(product));

			ProductSetInput productSetInput = Mapper.Map<ProductSetInput>(product);

			var variables = new Dictionary<Type, object>
			{
				{ typeof(ProductSetPayload.Arguments.Input), productSetInput },
				{ typeof(QueryArgument.First<ProductVariantGQL>), DefaultFetchBulkSize },
				{ typeof(QueryArgument.After<ProductVariantGQL>), null },
				{ typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize },
				{ typeof(QueryArgument.After<MetafieldGQL>), null }
			};

			GraphQLQueryBuilder queryBuilder = new()
			{
				ConnectionPathDepth = ProductQueryConnectionDepth,
				ObjectPathDepth = ProductQueryObjectDepth
			};

			GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(ProductSetPayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<ProductMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.ProductSetPayload?.UserErrors);

			ProductDataGQL returnedProduct = response.ProductSetPayload?.Product;

			if (returnedProduct?.VariantsCount > ShopifyConstants.ProductVarantsLimit)
				returnedProduct.Variants = (await GetProductVariantsAsync(new ProductVariantsQueryFilter() { ProductId = FilterArgument<string>.New(returnedProduct.GetNumericId()) }, cancellationToken)).ToList();

			return returnedProduct;
		}
	}
}
