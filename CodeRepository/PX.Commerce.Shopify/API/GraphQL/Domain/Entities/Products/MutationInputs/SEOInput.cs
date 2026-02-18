#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for a product SEO information.
/// </summary>
public class SEOInput
{
	/// <summary>
	/// Gets or sets the SEO Description.
	/// </summary>
	/// <value>The SEO Description.</value>
	[JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
	public string? Description { get; set; }

	/// <summary>
	/// Gets or sets the SEO Title.
	/// </summary>
	/// <value>The SEO Title.</value>
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string? Title { get; set; }
}
