#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of webhooks response from Shopify.
/// </summary>
public class WebhooksResponse : IEntitiesResponses<WebhookSubscriptionDataGQL, WebhooksResponseData>
{
	/// <inheritdoc />
	[JsonProperty("webhookSubscriptions")]
	public WebhooksResponseData? TEntitiesData { get; set; }
}
