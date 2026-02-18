#nullable enable

using PX.Commerce.Core;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Performs data operations with webhooks through Shopify's GraphQL API.
/// </summary>
public class WebHookGQLDataProvider : SPGraphQLDataProvider, IWebHookGQLDataProvider
{
	/// <summary>
	/// Creates a new instance of the <see cref="WebHookGQLDataProvider"/> that uses the specified GraphQLAPIService.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public WebHookGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc />
	public async Task<WebhookSubscriptionDataGQL?> CreateWebhookAsync(
		WebhookSubscriptionDataGQL webhookSubscriptionDataGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (webhookSubscriptionDataGQL == null) throw new ArgumentException(nameof(webhookSubscriptionDataGQL));

		var webhookSubscriptionInput = new WebhookSubscriptionInput()
		{
			Uri = webhookSubscriptionDataGQL?.Endpoint?.WebhookHttpEndpoint?.CallbackUrl,
			Format = webhookSubscriptionDataGQL?.Format,
			Filter = webhookSubscriptionDataGQL?.Filter,
			IncludeFields = webhookSubscriptionDataGQL?.IncludeFields,
			MetafieldNamespaces = webhookSubscriptionDataGQL?.MetafieldNamespaces,
		};

		var variables = new Dictionary<Type, object>
		{
			{ typeof(WebhookSubscriptionCreatePayload.Arguments.Input), webhookSubscriptionInput},
			{ typeof(WebhookSubscriptionCreatePayload.Arguments.Topic), webhookSubscriptionDataGQL?.Topic ?? string.Empty },
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(WebhookSubscriptionCreatePayload), GraphQLQueryType.Mutation, variables, graphQLQueryConfig);

		var response = await MutationAsync<WebhookMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.WebhookSubscriptionCreatePayload?.UserErrors);

		return response?.WebhookSubscriptionCreatePayload?.WebhookSubscription;
	}

	/// <inheritdoc />
	public async Task<string> DeleteWebhookAsync(string webhookID, GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(webhookID)) throw new ArgumentException(nameof(webhookID));

		var variables = new Dictionary<Type, object>
		{
			{ typeof(WebhookSubscriptionDeletePayload.Arguments.Id), webhookID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.WebhookSubscription)}
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(WebhookSubscriptionDeletePayload), GraphQLQueryType.Mutation, variables, graphQLQueryConfig);

		var response = await MutationAsync<WebhookMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.WebhookSubscriptionDeletePayload?.UserErrors);

		return response?.WebhookSubscriptionDeletePayload?.DeletedWebhookSubscriptionId ?? string.Empty;
	}

	/// <inheritdoc />
	public virtual async Task<WebhookSubscriptionDataGQL?> GetWebhookByIDAsync(
		string webhookID,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		var variables = new Dictionary<Type, object>
		{
			{ typeof(QueryArgument.ID<WebhookSubscriptionDataGQL>), webhookID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.WebhookSubscription)}
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(WebhookSubscriptionDataGQL), GraphQLQueryType.Node, variables, graphQLQueryConfig);

		return await GetSingleAsync<WebhookSubscriptionDataGQL, WebhookResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc />
	public async Task<IEnumerable<WebhookSubscriptionDataGQL>> GetWebhooksAsync(
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		IGQLFilter filter,
		CancellationToken cancellationToken = default,
		params string[] specifiedFieldsOnly)
	{
		var variables = new Dictionary<Type, object>
		{
			{ typeof(QueryArgument.First<WebhookSubscriptionDataGQL>), graphQLQueryConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields)
				? DefaultFetchBulkSizeWithSubfields
				: DefaultFetchBulkSize},
			{ typeof(QueryArgument.After<WebhookSubscriptionDataGQL>), null!}
		};

		if (filter != null)
			variables[typeof(QueryArgument.Query<WebhookSubscriptionDataGQL>)] = filter.GetQuery();

		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(WebhookSubscriptionDataGQL), GraphQLQueryType.Connection, variables, graphQLQueryConfig, specifiedFieldsOnly);
		return await GetAllAsync<WebhookSubscriptionDataGQL, WebhooksResponseData, WebhooksResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc />
	public async Task<WebhookSubscriptionDataGQL?> UpdateWebhookAsync(
		string webhookID,
		WebhookSubscriptionDataGQL webhookSubscriptionDataGQL,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(webhookID)) throw new ArgumentException(nameof(webhookID));
		if (webhookSubscriptionDataGQL == null) throw new ArgumentException(nameof(webhookSubscriptionDataGQL));

		var webhookSubscriptionInput = new WebhookSubscriptionInput()
		{
			Uri = webhookSubscriptionDataGQL?.Endpoint?.WebhookHttpEndpoint?.CallbackUrl,
			Format = webhookSubscriptionDataGQL?.Format,
			Filter = webhookSubscriptionDataGQL?.Filter,
			IncludeFields = webhookSubscriptionDataGQL?.IncludeFields,
			MetafieldNamespaces = webhookSubscriptionDataGQL?.MetafieldNamespaces,
		};

		var variables = new Dictionary<Type, object>
		{
			{ typeof(WebhookSubscriptionUpdatePayload.Arguments.Id), webhookID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.WebhookSubscription)},
			{ typeof(WebhookSubscriptionUpdatePayload.Arguments.Input), webhookSubscriptionInput},
		};
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(WebhookSubscriptionUpdatePayload), GraphQLQueryType.Mutation, variables, graphQLQueryConfig);

		var response = await MutationAsync<WebhookMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.WebhookSubscriptionUpdatePayload?.UserErrors);

		return response?.WebhookSubscriptionUpdatePayload?.WebhookSubscription;
	}
}
