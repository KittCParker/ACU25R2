#nullable enable

using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with Fulfillment Orders in an external system.
/// </summary>
public interface IFulfillmentOrderGQLDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Marks a fulfillment order as canceled.
	/// </summary>
	/// <param name="fulfillmentOrderID">The ID of the fulfillment order to mark as canceled.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>A tuple that contains the fulfillment order that was marked as canceled and the fulfillment order that was created to replace the canceled fulfillment order respectively.</returns>
	Task<(FulfillmentOrderGQL? CanceledFulfillmentOrder, FulfillmentOrderGQL? ReplacementFulfillmentOrder)> CancelFulfillmentOrderByIDAsync(
		string fulfillmentOrderID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the fulfillment order with the specified ID.
	/// </summary>
	/// <param name="fulfillmentOrderID">The ID of the fulfillment order to retrieve.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved fulfillment order data.</returns>
	Task<FulfillmentOrderGQL?> GetFulfillmentOrderByIDAsync(string fulfillmentOrderID, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get fulfillment orders with or without filter
	/// </summary>
	/// <param name="filter">The query filter.</param>
	/// <param name="includeClosed">Whether to include closed fulfillment orders. False by default.</param>
	/// <param name="sortKeyFieldName">The sort fulfillment order key. ID by default.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Specific fields to be retrieved.</param>
	/// <returns>The retrieved fulfillment order data.</returns>
	IAsyncEnumerable<FulfillmentOrderGQL> GetFulfillmentOrdersAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		IGQLFilter filter,
		bool includeClosed = false,
		string sortKeyFieldName = null!,
		CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly);

	/// <inheritdoc cref="HoldFulfillmentOrderAsync(string, FulfillmentOrderGQL, GraphQLQueryBuilderConfig, CancellationToken)"/>
	Task<(FulfillmentOrderGQL? FulfillmentOrder, FulfillmentOrderGQL? RemainingFulfillmentOrder)> HoldFulfillmentOrderAsync(
		string fulfillmentOrderID,
		FulfillmentOrderGQL fulfillmentOrderGQL,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Applies a fulfillment hold on an open fulfillment order.
	/// </summary>
	/// <param name="fulfillmentOrderID">The ID of the fulfillment order on which a fulfillment hold is applied.</param>
	/// <param name="fulfillmentOrderGQL">The fulfillment order data that contains details of the fulfillment hold applied on the fulfillment order.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>A tuple that contains the fulfillment order on which a fulfillment hold was applied
	/// and the remaining fulfillment order containing the line items to which the hold wasn't applied,
	/// if specific line items were specified to be placed on hold.</returns>
	Task<(FulfillmentOrderGQL? FulfillmentOrder, FulfillmentOrderGQL? RemainingFulfillmentOrder)> HoldFulfillmentOrderAsync(
		string fulfillmentOrderID,
		FulfillmentOrderGQL fulfillmentOrderGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Changes the location which is assigned to fulfill a number of unfulfilled fulfillment order line items.
	/// </summary>
	/// <param name="fulfillmentOrderGQL">The fulfillment order that contains the ID of the fulfillment order to be moved.
	/// If <see cref="FulfillmentOrderGQL.FulfillmentOrderLineItemsList"/> left blank, then all unfulfilled line items belonging to the fulfillment order are moved.
	/// </param>
	/// <param name="newLocationID">The ID of the location where the fulfillment order will be moved.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>A tuple that contains the fulfillment order on which a fulfillment hold was applied
	/// and the remaining fulfillment order containing the line items to which the hold wasn't applied,
	/// if specific line items were specified to be placed on hold.</returns>
	Task<(FulfillmentOrderGQL? OriginalFulfillmentOrder, FulfillmentOrderGQL? MovedFulfillmentOrder)> MoveFulfillmentOrderAsync(
		FulfillmentOrderGQL fulfillmentOrderGQL,
		string newLocationID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Releases the fulfillment hold on a fulfillment order.
	/// </summary>
	/// <param name="fulfillmentOrderID">The ID of the fulfillment order on which a fulfillment hold is applied.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>A tuple that contains the fulfillment order on which a fulfillment hold was applied
	/// and the remaining fulfillment order containing the line items to which the hold wasn't applied,
	/// if specific line items were specified to be placed on hold.</returns>
	Task<FulfillmentOrderGQL?> ReleaseHoldFulfillmentOrderAsync(string fulfillmentOrderID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default);
}
