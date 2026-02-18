#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for image.
/// </summary>
public class ImageInput
{
	/// <summary>
	/// Gets or sets the alt text associated with the media.
	/// </summary>
	/// <value>The alt text associated with the media.</value>
	[JsonProperty("altText", NullValueHandling = NullValueHandling.Ignore)]
	public string? AltText { get; set; }

	/// <summary>
	/// Gets or sets the image globally-unique ID.
	/// </summary>
	/// <value>The image globally-unique ID.</value>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the URL of the image.
	/// </summary>
	/// <value>The URL of the image.</value>
	[JsonProperty("src", NullValueHandling = NullValueHandling.Ignore)]
	public string? Src { get; set; }
}
