#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents metafields mutations for Shopify.
/// </summary>
public class MetafieldMutation
{
	/// <summary>
	/// Gets or sets the payload for the "metafieldsSet" mutation.
	/// </summary>
	[JsonProperty("metafieldsSet")]
	public MetafieldsSetPayload? MetafieldsSetPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "metafieldsDelete" mutation.
	/// </summary>
	[JsonProperty("metafieldsDelete")]
	public MetafieldsDeletePayload? MetafieldsDeletePayload { get; set; }
}
