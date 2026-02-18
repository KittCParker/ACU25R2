#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option creation.
/// </summary>
public class OptionUpdateInput
{
	/// <summary>
	/// Gets or sets the product option globally-unique identifier.
	/// </summary>
	/// <value>The product option globally-unique identifier.</value>
	[JsonProperty("id", Required = Required.Always)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the metafield the option is linked to.
	/// </summary>
	/// <value>The metafield the option is linked to.</value>
	[JsonProperty("linkedMetafield", NullValueHandling = NullValueHandling.Ignore)]
	public LinkedMetafieldUpdateInput? LinkedMetafield { get; set; }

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
}
