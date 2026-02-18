using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with metafields in an external system.
/// </summary>
public interface IMetafieldsGQLDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Get all metafield definitions for the specified <paramref name="entityType"/>.
	/// </summary>
	/// <param name="entityType">The entity type the metafields should be fetched for.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>The metafield definitions for the specified <paramref name="entityType"/>.</returns>
	Task<IEnumerable<MetafieldDefintionGQL>> GetAllForEntityTypeAsync(string entityType, CancellationToken cancellationToken = default);

	/// <summary>
	///  Sets the specified <paramref name="metafieldsToSet"/> within the 'metafieldsSet' mutation.
	/// </summary>
	/// <param name="metafieldsToSet">The metafields to be set.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>The list of updated metafields.</returns>
	Task<IEnumerable<MetafieldGQL>> SetMetafieldsAsync(IEnumerable<MetafieldGQL> metafieldsToSet, CancellationToken cancellationToken = default);

	/// <summary>
	///  Sets the specified <paramref name="metafieldsToDelete"/> within the 'metafieldsDelete' mutation.
	/// </summary>
	/// <param name="metafieldsToDelete">The metafields to be removed.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	/// <returns>The list of removed metafields.</returns>
	Task<IEnumerable<MetafieldIdentifierGQL>> DeleteMetafieldsAsync(IEnumerable<MetafieldGQL> metafieldsToDelete, CancellationToken cancellationToken = default);
}
