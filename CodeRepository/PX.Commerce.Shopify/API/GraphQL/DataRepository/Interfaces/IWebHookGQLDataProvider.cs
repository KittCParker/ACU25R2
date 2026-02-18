#nullable enable

using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with webhooks in an external system.
/// </summary>
public interface IWebHookGQLDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Creates a new webhook subscription.
	/// </summary>
	/// <param name="webhookSubscriptionDataGQL">The input fields for a webhook subscription.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The created webhook.</returns>
	Task<WebhookSubscriptionDataGQL?> CreateWebhookAsync(
		WebhookSubscriptionDataGQL webhookSubscriptionDataGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Deletes a webhook subscription.
	/// </summary>
	/// <param name="webhookID">The ID of the webhook subscription to delete.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The ID of the deleted webhook subscription.</returns>
	Task<string> DeleteWebhookAsync(
		string webhookID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the webhook with the specified ID.
	/// </summary>
	/// <param name="webhookID">The ID of the webhook to retrieve.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved webhook data.</returns>
	Task<WebhookSubscriptionDataGQL?> GetWebhookByIDAsync(string webhookID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get webhooks with or without filter.
	/// </summary>
	/// <param name="filter">The query filter.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <param name="specifiedFieldsOnly">Names of fields that should be retrieved.</param>
	/// <returns>The retrieved webhook data.</returns>
	Task<IEnumerable<WebhookSubscriptionDataGQL>> GetWebhooksAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		IGQLFilter filter,
		CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly);

	/// <summary>
	/// Updates the webhook.
	/// </summary>
	/// <param name="webhookID">The ID of the webhook to update.</param>
	/// <param name="webhookSubscriptionDataGQL">The webhook to be updated to.</param>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated webhook.</returns>
	Task<WebhookSubscriptionDataGQL?> UpdateWebhookAsync(
		string webhookID,
		WebhookSubscriptionDataGQL webhookSubscriptionDataGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default);
}
