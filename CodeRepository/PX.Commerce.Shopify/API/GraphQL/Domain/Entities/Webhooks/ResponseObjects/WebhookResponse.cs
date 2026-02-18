#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single webhook response from Shopify.
/// </summary>
public class WebhookResponse : IEntityResponse<WebhookSubscriptionDataGQL>
{
	/// <inheritdoc />
	[JsonProperty("webhookSubscription")]
	public WebhookSubscriptionDataGQL? TEntityData { get; set; }
}
