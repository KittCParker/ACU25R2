#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with product variants in an external system.
/// </summary>
public interface IProductVariantDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Gets all product variants in the store.
	/// </summary>
	/// <param name="filter">A filter criteria for the query.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">A list of fields to be included only.</param>
	/// <returns>An IEnumerable of the retrieved companies.</returns>
	Task<IEnumerable<ProductVariantGQL>> GetProductVariantsAsync(IGQLFilter filter, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

	/// <summary>
	/// Performs productVariantBulkUpdate mutation.
	/// </summary>
	/// <param name="productWithVariantData">The product data with variants to update.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product data.</returns>
	Task<ProductDataGQL> UpdateProductVariantsBulkAsync(ProductDataGQL productWithVariantData, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productVariantBulkUpdate mutation.to update related Inventory data
	/// </summary>
	/// <param name="productId">The product id the variants belong to.</param>
	/// <param name="variantsBulkInputs">The list of update data</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product with product variants data</returns>
	Task<ProductDataGQL> UpdateProductVariantInventoryBulkAsync(string productId, List<ProductVariantsBulkInput> variantsBulkInputs, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productVariantBulkCreate mutation.
	/// </summary>
	/// <param name="productWithVariantData">The product data with variants to create.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The product data.</returns>
	Task<ProductDataGQL> CreateProductVariantsBulkAsync(ProductDataGQL productWithVariantData, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productVariantBulkDelete mutation.
	/// </summary>
	/// <param name="productId">The product id the variants belong to.</param>
	/// <param name="variantIds">The variant ids to be deleted.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product data.</returns>
	Task<ProductDataGQL> DeleteProductVariantsBulkAsync(string productId, IEnumerable<string> variantIds, CancellationToken cancellationToken = default);
}
