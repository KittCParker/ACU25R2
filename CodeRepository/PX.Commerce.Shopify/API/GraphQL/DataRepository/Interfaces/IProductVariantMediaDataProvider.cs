#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with product variant medias in an external system.
/// </summary>
public interface IProductVariantMediaDataProvider
{
	/// <summary>
	/// Performs productVariantAppendMedia mutation.
	/// </summary>
	/// <param name="productId">The product id the product variants belong to.</param>
	/// <param name="productVariantAppendMediaInputs">The product variant append media input.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product.</returns>
	Task<ProductDataGQL?> AppendProductVariantMediaAsync(string productId, IEnumerable<ProductVariantAppendMediaInput> productVariantAppendMediaInputs, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productVariantDetachMedia mutation.
	/// </summary>
	/// <param name="productId">The product id the product variants belong to.</param>
	/// <param name="productVariantDetachMediaInputs">The product variant detach media input.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product.</returns>
	Task<ProductDataGQL?> DetachProductVariantMediaAsync(string productId, IEnumerable<ProductVariantDetachMediaInput> productVariantDetachMediaInputs, CancellationToken cancellationToken = default);
}
