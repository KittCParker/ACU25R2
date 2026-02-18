#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for linked metafield update.
/// </summary>
public class LinkedMetafieldUpdateInput
{
	/// <summary>
	/// Gets or sets the key of the metafield this option is linked to.
	/// </summary>
	/// <value>The key of the metafield this option is linked to.</value>
	[JsonProperty("key", Required = Required.Always)]
	public string? Key { get; set; }

	/// <summary>
	/// Gets or sets the namespace of the metafield this option is linked to.
	/// </summary>
	/// <value>The namespace of the metafield this option is linked to.</value>
	[JsonProperty("namespace", Required = Required.Always)]
	public string? Namespace { get; set; }
}
