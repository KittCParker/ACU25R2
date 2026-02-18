#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a media image.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "MediaImage")]
public class MediaImageGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the word or phrase to share the nature or contents of a media.
	/// </summary>
	/// <value>The word or phrase to share the nature or contents of a media.</value>
	[JsonProperty("alt")]
	[GraphQLField("alt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Alt { get; set; }

	/// <summary>
	/// Gets or sets the status of the file.
	/// </summary>
	/// <value>The status of the file.</value>
	/// <remarks>The values to use are here <see cref="ProcessingStatus"/>.</remarks>
	[JsonProperty("fileStatus")]
	[GraphQLField("fileStatus", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? FileStatus { get; set; }

	/// <summary>
	/// Gets or sets the image for the media.
	/// </summary>
	/// <value>The image for the media.</value>
	/// <remarks>Returns null until status is READY.</remarks>
	[JsonProperty("image")]
	[GraphQLField("image", GraphQLConstants.DataType.Object, typeof(ImageGQL))]
	public ImageGQL? Image { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the file was last updated.
	/// </summary>
	/// <value>The date and time when the file was last updated.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime UpdatedAt { get; set; }
}
