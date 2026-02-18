#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with product medias in an external system.
/// </summary>
public interface IProductMediaDataProvider : IProductVariantMediaDataProvider
{
	/// <summary>
	/// Performs productCreateMedia mutation.
	/// </summary>
	/// <param name="productMedia">The product media to create.</param>
	/// <param name="productId">The product id the media to be added to.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The created media.</returns>
	Task<IEnumerable<MediaGQL>?> CreateProductMediaAsync(MediaGQL productMedia, string productId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productCreateMedia mutation.
	/// </summary>
	/// <param name="productWithMediaToCreate">The product with media to create.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The added medias.</returns>
	Task<IEnumerable<MediaGQL>?> CreateProductMediaAsync(ProductDataGQL productWithMediaToCreate, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productUpdateMedia mutation.
	/// </summary>
	/// <param name="productWithMediaToUpdate">The product with media to update.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated medias.</returns>
	Task<IEnumerable<MediaGQL>?> UpdateProductMediaAsync(ProductDataGQL productWithMediaToUpdate, CancellationToken cancellationToken = default);

	/// <summary>
	/// Performs productDeleteMedia mutation.
	/// </summary>
	/// <param name="productId">The product id the medias to be deleted.</param>
	/// <param name="mediaIds">The list of media ids to be deleted.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated product.</returns>
	Task<ProductDataGQL?> DeleteProductMediaAsync(string productId, IEnumerable<string> mediaIds, CancellationToken cancellationToken = default);
}
