#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of webhooks.
/// </summary>
public class WebhooksResponseData :
	EntitiesResponse<WebhookSubscriptionDataGQL, WebhookNode>,
	INodeListResponse<WebhookSubscriptionDataGQL>,
	IEdgesResponse<WebhookSubscriptionDataGQL, WebhookNode>
{
}
