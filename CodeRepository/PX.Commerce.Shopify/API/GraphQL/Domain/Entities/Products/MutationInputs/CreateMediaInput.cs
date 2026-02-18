#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for media creation.
/// </summary>
public class CreateMediaInput
{
	/// <summary>
	/// Gets or sets the alt text associated with the media.
	/// </summary>
	/// <value>The alt text associated with the media.</value>
	[JsonProperty("alt")]
	public string? Alt { get; set; }

	/// <summary>
	/// Gets or sets the media content type.
	/// </summary>
	/// <value>The media content type.</value>
	/// <remarks>The values to use are here <see cref="MediaContentTypeGQL"/>.</remarks>
	[JsonProperty("mediaContentType", Required = Required.Always)]
	public string? ContentType { get; set; }

	/// <summary>
	/// Gets or sets the original source of the media object.
	/// </summary>
	/// <value>The original source of the media object.</value>
	/// <remarks>This might be an external URL or a staged upload URL.</remarks>
	[JsonProperty("originalSource", Required = Required.Always)]
	public string? OriginalSource { get; set; }
}
