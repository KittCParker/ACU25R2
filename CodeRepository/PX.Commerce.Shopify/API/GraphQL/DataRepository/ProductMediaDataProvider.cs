#nullable enable
using AutoMapper;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL.DataRepository;

/// <summary>
/// Provides logic to perform CRUD operations with product media.
/// </summary>
public class ProductMediaDataProvider : SPGraphQLDataProvider, IProductMediaDataProvider
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ProductMediaDataProvider"/>.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public ProductMediaDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper)
		: base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc />
	public async Task<IEnumerable<MediaGQL>?> CreateProductMediaAsync(ProductDataGQL productWithMediaToCreate, CancellationToken cancellationToken = default)
	{
		if (productWithMediaToCreate is null)
			throw new ArgumentNullException(nameof(productWithMediaToCreate));

		if (string.IsNullOrWhiteSpace(productWithMediaToCreate.Id))
			throw new ArgumentNullException(nameof(productWithMediaToCreate.Id));

		if (!productWithMediaToCreate.Medias.Any())
			return [];

		IEnumerable<CreateMediaInput> productMediasToCreate = this.Mapper.Map<IEnumerable<CreateMediaInput>>(productWithMediaToCreate);

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductCreateMediaPayload.Arguments.ProductId), productWithMediaToCreate.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductCreateMediaPayload.Arguments.Media), productMediasToCreate }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductCreateMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductCreateMediaPayload?.UserErrors);

		return response.ProductCreateMediaPayload?.Media;
	}

	/// <inheritdoc />
	public async Task<IEnumerable<MediaGQL>?> CreateProductMediaAsync(MediaGQL productMedia, string productId, CancellationToken cancellationToken = default)
	{
		if (productMedia is null)
			throw new ArgumentNullException(nameof(productMedia));

		if (string.IsNullOrWhiteSpace(productId))
			throw new ArgumentNullException(nameof(productId));

		CreateMediaInput productMediaToCreate = this.Mapper.Map<CreateMediaInput>(productMedia);

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductCreateMediaPayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductCreateMediaPayload.Arguments.Media), productMediaToCreate }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductCreateMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductCreateMediaPayload?.UserErrors);

		return response.ProductCreateMediaPayload?.Media;
	}

	/// <inheritdoc />
	public async Task<ProductDataGQL?> DeleteProductMediaAsync(string productId, IEnumerable<string> mediaIds, CancellationToken cancellationToken = default)
	{
		if (productId is null)
			throw new ArgumentNullException(nameof(productId));

		if (mediaIds is null || !mediaIds.Any() || mediaIds.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException(nameof(mediaIds));

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductDeleteMediaPayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductDeleteMediaPayload.Arguments.MediaIds), mediaIds.Select(mediaId => mediaId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.MediaImage)) }
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductDeleteMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductDeleteMediaPayload?.UserErrors);

		return response.ProductDeleteMediaPayload?.Product;
	}

	/// <inheritdoc />
	public async Task<IEnumerable<MediaGQL>?> UpdateProductMediaAsync(ProductDataGQL productWithMediaToUpdate, CancellationToken cancellationToken = default)
	{
		if (productWithMediaToUpdate is null)
			throw new ArgumentNullException(nameof(productWithMediaToUpdate));

		if (!productWithMediaToUpdate.Medias.Any())
			return productWithMediaToUpdate.Medias;

		IEnumerable<UpdateMediaInput> productMediasToUpdate = this.Mapper.Map<IEnumerable<UpdateMediaInput>>(productWithMediaToUpdate);

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductUpdateMediaPayload.Arguments.ProductId), productWithMediaToUpdate.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductUpdateMediaPayload.Arguments.Media), productMediasToUpdate }
		};

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductUpdateMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductUpdateMediaPayload?.UserErrors);

		return response.ProductUpdateMediaPayload?.Media;
	}

	/// <inheritdoc />
	public async Task<ProductDataGQL?> AppendProductVariantMediaAsync(string productId, IEnumerable<ProductVariantAppendMediaInput> productVariantAppendMediaInputs, CancellationToken cancellationToken = default)
	{
		if (productId is null)
			throw new ArgumentNullException(nameof(productId));

		if (productVariantAppendMediaInputs is null
			|| !productVariantAppendMediaInputs.Any())
			throw new ArgumentNullException(nameof(productVariantAppendMediaInputs));

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductVariantAppendMediaPayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductVariantAppendMediaPayload.Arguments.VariantMedia), productVariantAppendMediaInputs }
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductVariantAppendMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductVariantMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductVariantAppendMediaPayload?.UserErrors);

		return response.ProductVariantAppendMediaPayload?.Product;
	}

	/// <inheritdoc />
	public async Task<ProductDataGQL?> DetachProductVariantMediaAsync(string productId, IEnumerable<ProductVariantDetachMediaInput> productVariantDetachMediaInputs, CancellationToken cancellationToken = default)
	{
		if (productId is null)
			throw new ArgumentNullException(nameof(productId));

		if (productVariantDetachMediaInputs is null
			|| !productVariantDetachMediaInputs.Any())
			throw new ArgumentNullException(nameof(productVariantDetachMediaInputs));

		var variables = new Dictionary<Type, object>
		{
			{ typeof(ProductVariantDetachMediaPayload.Arguments.ProductId), productId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product) },
			{ typeof(ProductVariantDetachMediaPayload.Arguments.VariantMedia), productVariantDetachMediaInputs }
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ProductVariantDetachMediaPayload), GraphQLQueryType.Mutation, variables, true, true);

		var response = await MutationAsync<ProductVariantMediaMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response.ProductVariantDetachMediaPayload?.UserErrors);

		return response.ProductVariantDetachMediaPayload?.Product;
	}
}
