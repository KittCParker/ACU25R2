#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for linked metafield creation.
/// </summary>
public class LinkedMetafieldCreateInput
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

	/// <summary>
	/// Gets or sets the list of values associated with the option.
	/// </summary>
	/// <value>The list of values associated with the option.</value>
	[JsonProperty("values", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<string>? Values { get; set; }
}
