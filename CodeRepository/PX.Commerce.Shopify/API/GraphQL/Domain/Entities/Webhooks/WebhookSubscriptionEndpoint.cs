#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an endpoint to which webhook subscriptions send webhooks events.
/// </summary>
public class WebhookSubscriptionEndpoint
{
	/// <summary>
	/// Gets or sets a HTTPS endpoint to which webhook subscriptions send POST requests.
	/// </summary>
	[JsonProperty("WebhookHttpEndpoint")]
	[GraphQLField("WebhookHttpEndpoint", GraphQLConstants.DataType.Object, typeof(WebhookHttpEndpointGQL))]
	public WebhookHttpEndpointGQL? WebhookHttpEndpoint { get; set; }
}
