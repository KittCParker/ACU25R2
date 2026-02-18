#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product option creation/update.
/// </summary>
public class OptionSetInput
{
	/// <summary>
	/// Gets or sets the product option to update.
	/// </summary>
	/// <value>The product option to update.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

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
	public IEnumerable<OptionValueSetInput>? Values { get; set; }
}
