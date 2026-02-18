#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with Draft Orders in an external system.
/// </summary>
public interface IDraftOrderProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Gets the draft order with the specified ID.
	/// </summary>
	/// <param name="draftOrderId">The ID of the order to retrieve.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved draft order data.</returns>
	public Task<DraftOrderDataGQL> GetDraftOrderByIDAsync(string draftOrderId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Retrieves a draft order with all details by its ID.
	/// </summary>
	/// <param name="orderId">The ID of the draft order to retrieve.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The draft order data with details.</returns>
	public Task<DraftOrderDataGQL> GetDraftOrderWithDetailsAsync(string orderId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Retrieves a collection of draft orders from the external system, with optional filtering, sorting, and field selection.
	/// </summary>
	/// <param name="filter">The query filter to apply when retrieving draft orders.</param>
	/// <param name="sortKeyFieldName">The field name used to sort the results. The default value is <see cref="OrderSortKeys.UpdatedAt"/>.</param>
	/// <param name="queryOptions">Additional query options to customize the GraphQL request.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved draft order data.</returns>
	public IAsyncEnumerable<DraftOrderDataGQL> GetDraftOrdersAsync(IGQLFilter filter, GraphQLQueryOptions queryOptions, string sortKeyFieldName = OrderSortKeys.UpdatedAt, CancellationToken cancellationToken = default);

	/// <inheritdoc />
	/// <summary>
	/// Creates a new draft order in the external system using the provided input.
	/// </summary>
	/// <param name="draftOrder">The draft order data to create.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The created draft order.</returns>
	public Task<DraftOrderDataGQL> CreateDraftOrderAsync(DraftOrderDataGQL draftOrder, CancellationToken cancellationToken = default);

	/// <summary>
	/// Updates a draft order in the store.
	/// </summary>
	/// <param name="draftOrder">Draft order details.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated draft order.</returns>
	public Task<DraftOrderDataGQL> UpdateDraftOrderAsync(DraftOrderDataGQL draftOrder, CancellationToken cancellationToken = default);
}
