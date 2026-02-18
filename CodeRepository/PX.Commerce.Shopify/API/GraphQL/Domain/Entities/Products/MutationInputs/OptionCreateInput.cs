#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option creation.
/// </summary>
public class OptionCreateInput
{
	/// <summary>
	/// Gets or sets the metafield the option is linked to.
	/// </summary>
	/// <value>The metafield the option is linked to.</value>
	[JsonProperty("linkedMetafield", NullValueHandling = NullValueHandling.Ignore)]
	public LinkedMetafieldCreateInput? LinkedMetafield { get; set; }

	/// <summary>
	/// Gets or sets the name of the option.
	/// </summary>
	/// <value>The name of the option.</value>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the position of the option.
	/// </summary>
	/// <value>The position of the option.</value>
	[JsonProperty("position", NullValueHandling = NullValueHandling.Ignore)]
	public int? Position { get; set; }

	/// <summary>
	/// Gets or sets the position of the option.
	/// </summary>
	/// <value>The position of the option.</value>
	[JsonProperty("values", NullValueHandling = NullValueHandling.Ignore)]
	public IEnumerable<OptionValueCreateInput>? Values { get; set; }
}
