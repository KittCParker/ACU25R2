#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents publishable resource mutations for Shopify.
/// </summary>
public class PublishableMutation
{
	/// <summary>
	/// Gets or sets the payload for the "publishablePublish" mutation.
	/// </summary>
	[JsonProperty("publishablePublish")]
	public PublishablePublishPayload? PublishablePublishPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "publishableUnpublish" mutation.
	/// </summary>
	[JsonProperty("publishableUnpublish")]
	public PublishableUnpublishPayload? PublishableUnpublishPayload { get; set; }
}
