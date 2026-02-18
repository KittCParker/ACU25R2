using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for performing CRUD tasks with products in an external system.
	/// </summary>
	public interface IProductGQLDataProvider : IProductVariantDataProvider
	{
		/// <summary>
		/// Gets all products in the store.
		/// </summary>
		/// <param name="filter">A filter criteria for the query.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <param name="specifiedFieldsOnly">A list of fields to be included only.</param>
		/// <returns>An IEnumerable of the retrieved products.</returns>
		IAsyncEnumerable<ProductDataGQL> GetProductsAsync(IGQLFilter filter, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Gets all products in the store.
		/// </summary>
		/// <param name="filter">A filter criteria for the query.</param>
		/// <param name="pageSizeForConnections">The page size for the connections to limit the query cost.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <param name="specifiedFieldsOnly">A list of fields to be included only.</param>
		/// <returns>An IEnumerable of the retrieved products.</returns>
		IAsyncEnumerable<ProductDataGQL> GetProductsAsync(IGQLFilter filter, int? pageSizeForConnections = null, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Gets the product by specified <paramref name="productId"/>.
		/// </summary>
		/// <param name="productId">The product Id.</param>
		/// <param name="includeMetafields">The value that defines if the metafields should be requested.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <param name="specifiedFieldsOnly">A list of fields to be included only.</param>
		/// <returns>The product.</returns>
		Task<ProductDataGQL> GetProductByIdAsync(string productId, bool includeMetafields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Performs productUpdate mutation.
		/// </summary>
		/// <param name="product">The product data to update.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The updated product data.</returns>
		Task<ProductDataGQL> UpdateProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default);

		/// <summary>
		/// Performs productCreate mutation.
		/// </summary>
		/// <param name="product">The product data to create.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The created product data.</returns>
		Task<ProductDataGQL> CreateProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default);

		/// <summary>
		/// Performs productDelete mutation.
		/// </summary>
		/// <param name="product">The product data to delete.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The deleted product id.</returns>
		Task<string> DeleteProductAsync(ProductDataGQL product, CancellationToken cancellationToken = default);

		/// <summary>
		/// Publishes the specified product <paramref name="productId"/> to the specified publications <paramref name="publications"/>
		/// </summary>
		/// <param name="productId">The id of a product to be published.</param>
		/// <param name="publications">The publications (channels) the product to be published to.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>The publishable product that has been published.</returns>
		Task<PublishableGQL> PublishProductAsync(string productId, IEnumerable<PublicationGQL> publications, CancellationToken cancellationToken = default);

		/// <summary>
		/// Unpublishes the specified product <paramref name="productId"/> from the specified publications <paramref name="publications"/>
		/// </summary>
		/// <param name="productId">The id of a product to be unpublished.</param>
		/// <param name="publications">The publications (channels) the product to be unpublished from.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>The publishable product that has been unpublished.</returns>
		Task<PublishableGQL> UnpublishProductAsync(string productId, IEnumerable<PublicationGQL> publications, CancellationToken cancellationToken = default);

		/// <summary>
		/// Calls the productSet mutations that allows to create/update products with variants.
		/// </summary>
		/// <param name="product">The product to be created/updated.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>The created/updated product.</returns>
		Task<ProductDataGQL> ProductSetAsync(ProductDataGQL product, CancellationToken cancellationToken = default);

		/// <summary>
		/// Gets the product related medias with related metafields.
		/// </summary>
		/// <param name="productId">The product id the medias belong to.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <returns>The list of medias with metafields.</returns>
		/// <exception cref="ArgumentNullException"></exception>
		Task<List<MediaGQL>> GetProductMediaImages(string productId, CancellationToken cancellationToken = default);
	}
}
