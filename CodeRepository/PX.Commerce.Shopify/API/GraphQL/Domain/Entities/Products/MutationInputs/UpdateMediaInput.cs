#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for media update.
/// </summary>
public class UpdateMediaInput
{
	/// <summary>
	/// Gets or sets the alt text associated to the media.
	/// </summary>
	/// <value>The alt text associated to the media.</value>
	[JsonProperty("alt", NullValueHandling = NullValueHandling.Ignore)]
	public string? Alt { get; set; }

	/// <summary>
	/// Gets or sets the media ID to update.
	/// </summary>
	/// <value>The media ID to update.</value>
	[JsonProperty("id", Required = Required.Always)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the source from which to update the media preview image.
	/// </summary>
	/// <value>The source from which to update the media preview image.</value>
	/// <remarks>May be an external URL or staged upload URL.</remarks>
	[JsonProperty("previewImageSource", NullValueHandling = NullValueHandling.Ignore)]
	public string? PreviewImageSource { get; set; }
}
