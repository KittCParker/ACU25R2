#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a media preview image.
/// </summary>
public class MediaPreviewImageGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the preview image for the media.
	/// </summary>
	/// <value>The preview image for the media.</value>
	/// <remarks>Returns null until status is READY.</remarks>
	[JsonProperty("image")]
	[GraphQLField("image", GraphQLConstants.DataType.Object, typeof(ImageGQL))]
	public ImageGQL? Image { get; set; }

	/// <summary>
	/// Gets or sets the preview image for the media.
	/// </summary>
	/// <value>The preview image for the media.</value>
	/// <remarks>The values to use are here <see cref="ProcessingStatus"/>.</remarks>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Status { get; set; }
}
