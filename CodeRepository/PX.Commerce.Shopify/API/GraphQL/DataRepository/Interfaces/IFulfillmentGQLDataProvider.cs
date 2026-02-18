#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with fulfillments in an external system.
/// </summary>
public interface IFulfillmentGQLDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Cancels the fulfillment by the provided ID.
	/// </summary>
	/// <param name="fulfillmentID">The fulfillment ID to be canceled.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The canceled fulfillment.</returns>
	Task<FulfillmentGQL?> CancelFulfillmentByIDAsync(string fulfillmentID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default);

	/// <inheritdoc cref="CreateFulfillmentAsync(FulfillmentGQL, string, CancellationToken)"/>
	Task<FulfillmentGQL?> CreateFulfillmentAsync(FulfillmentGQL fulfillmentGQL, CancellationToken cancellationToken = default);

	/// <summary>
	/// Creates a fulfillment for one or many fulfillment orders.
	/// </summary>
	/// <param name="fulfillmentGQL">The fulfillment data used to create a fulfillment from fulfillment orders.</param>
	/// <param name="message">An optional message for the fulfillment request.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The created Fulfillment.</returns>
	Task<FulfillmentGQL?> CreateFulfillmentAsync(FulfillmentGQL fulfillmentGQL, string message, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get delivery profiles from shop.
	/// </summary>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Specific fields to be retrieved.</param>
	/// <returns>The retrieved delivery profile data.</returns>
	public IAsyncEnumerable<DeliveryProfileGQL> GetDeliveryProfileGQLAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly);

	/// <inheritdoc cref="GetFulfillmentByIDAsync(string, GraphQLQueryBuilderConfig, CancellationToken)"/>
	Task<FulfillmentGQL?> GetFulfillmentByIDAsync(string fulfillmentID, CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the fulfillment with the specified ID.
	/// </summary>
	/// <param name="fulfillmentID">The ID of the fulfillment to retrieve.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved fulfillment data.</returns>
	Task<FulfillmentGQL?> GetFulfillmentByIDAsync(string fulfillmentID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default);

	/// <summary>
	/// Updates the fulfillment tracking info.
	/// </summary>
	/// <param name="fulfillmentID">The fulfillment ID to be updated.</param>
	/// <param name="fulfillmentGQL">The fulfillment data that contains tracking information to be applied to fulfillment.</param>
	/// <param name="notifyCustomer">Whether if customer should be notified by the update.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated shipment.</returns>
	Task<FulfillmentGQL?> UpdateFulfillmentTrackingInfoAsync(
		string fulfillmentID,
		FulfillmentGQL fulfillmentGQL,
		bool? notifyCustomer,
		CancellationToken cancellationToken = default);
}
