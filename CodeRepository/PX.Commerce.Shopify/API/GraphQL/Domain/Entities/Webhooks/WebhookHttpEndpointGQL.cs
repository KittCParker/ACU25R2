#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a HTTPS endpoint to which webhook subscriptions send POST requests.
/// </summary>
public class WebhookHttpEndpointGQL
{
	/// <summary>
	/// Gets or sets the URL to which the webhooks events are sent.
	/// </summary>
	[JsonProperty("callbackUrl")]
	[GraphQLField("callbackUrl", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CallbackUrl { get; set; }
}
