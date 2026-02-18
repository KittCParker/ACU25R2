#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents webhooks mutation for Shopify.
/// </summary>
public class WebhookMutation
{
	/// <summary>
	/// Gets or sets the payload for the webhookSubscriptionCreate mutation.
	/// </summary>
	[JsonProperty("webhookSubscriptionCreate")]
	public WebhookSubscriptionCreatePayload? WebhookSubscriptionCreatePayload { get; set; }

	/// <summary>
	/// Gets or sets the webhookSubscriptionDelete mutation.
	/// </summary>
	[JsonProperty("webhookSubscriptionDelete")]
	public WebhookSubscriptionDeletePayload? WebhookSubscriptionDeletePayload { get; set; }

	/// <summary>
	/// Gets or sets the webhookSubscriptionUpdate mutation.
	/// </summary>
	[JsonProperty("webhookSubscriptionUpdate")]
	public WebhookSubscriptionUpdatePayload? WebhookSubscriptionUpdatePayload { get; set; }
}
