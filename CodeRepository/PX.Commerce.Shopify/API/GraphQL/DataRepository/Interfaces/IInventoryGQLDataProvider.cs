#nullable enable

using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with fulfillments in an external system.
/// </summary>
public interface IInventoryGQLDataProvider: IGQLDataProviderBase
{
	/// <summary>
	/// Get the specified inventory location from external store.
	/// </summary>
	/// <param name="locationId">The inventory location id</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The inventory location data</returns>
	Task<LocationGQL> GetLocationByIdAsync(string locationId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get all active inventory locations from externalStore.
	/// </summary>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="filter">The filter criteria for the query.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Specific fields to be retrieved.</param>
	/// <returns>The retrieved active location data.</returns>
	IAsyncEnumerable<LocationGQL> GetAllActiveInventoryLocationsAsync(GraphQLQueryBuilderConfig graphQLQueryConfig, IGQLFilter filter, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

	/// <summary>
	/// Get all inventory locations from externalStore.
	/// </summary>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Specific fields to be retrieved.</param>
	/// <returns>The retrieved location data.</returns>
	IAsyncEnumerable<LocationGQL> GetInventoryLocationsAsync(CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

	/// <summary>
	/// Get all inventory locations from externalStore.
	/// </summary>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="filter">The filter criteria for the query.</param>
	/// <param name="includeInactiveLocation">Whether to include the locations that are deactivated.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Specific fields to be retrieved.</param>
	/// <returns>The retrieved location data.</returns>
	IAsyncEnumerable<LocationGQL> GetInventoryLocationsAsync(GraphQLQueryBuilderConfig graphQLQueryConfig, IGQLFilter filter, bool includeInactiveLocation = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

	/// <summary>
	/// Set quantities of specified name using absolute values.
	/// </summary>
	/// <param name="inventory">The inventory quantities data</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The InventoryAdjustmentGroupGQL data</returns>
	Task<InventoryAdjustmentGroupGQL?> SetInventoryQuantities(InventoryLevelGQL inventory, CancellationToken cancellationToken = default);

	/// <summary>
	/// Updates an inventory item.
	/// </summary>
	/// <param name="inventoryItem">The inventory item data</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The InventoryItemGQL data</returns>
	Task<InventoryItemGQL?> UpdateInventoryItem(InventoryItemGQL inventoryItem, CancellationToken cancellationToken = default);

	/// <summary>
	/// Modify the activation status of an inventory item at locations. 
	/// </summary>
	/// <param name="inventoryItemId">The inventoryItem ID </param>
	/// <param name="bulkActivationInput">The InventoryBulkToggleActivationInput data list </param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The InventoryItemGQL data</returns>
	Task<InventoryItemGQL?> ActivateInventoryBulkToggle(string inventoryItemId, IEnumerable<InventoryBulkToggleActivationInput> bulkActivationInput, CancellationToken cancellationToken = default);
}
