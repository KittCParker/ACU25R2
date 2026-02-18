#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a media.
/// </summary>
[JsonObject(Description = "Product -> Product Image")]
[Description("Product Image")]
public class MediaGQL : BCAPIEntity, INode
{
	/// <summary>
	/// Gets or sets the word or phrase to share the nature or contents of a media.
	/// </summary>
	/// <value>The word or phrase to share the nature or contents of a media.</value>
	[JsonProperty("alt")]
	[GraphQLField("alt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "MediaImage")]
	[GraphQLField("alt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Model3d")]
	[GraphQLField("alt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Video")]
	public string? Alt { get; set; }

	/// <summary>
	/// Gets or sets the media globally-unique identifier.
	/// </summary>
	/// <value>The media globally-unique identifier.</value>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID, "MediaImage")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID, "Model3d")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID, "Video")]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the media content type.
	/// </summary>
	/// <value>The media content type.</value>
	/// <remarks>The values to use are here <see cref="MediaContentTypeGQL"/>.</remarks>
	[JsonProperty("mediaContentType")]
	[GraphQLField("mediaContentType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "MediaImage")]
	[GraphQLField("mediaContentType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Model3d")]
	[GraphQLField("mediaContentType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Video")]
	public string? MediaContentType { get; set; }

	/// <summary>
	/// Gets or sets the preview image for the media.
	/// </summary>
	/// <value>The preview image for the media.</value>
	[JsonProperty("preview")]
	[GraphQLField("preview", GraphQLConstants.DataType.Object, typeof(MediaPreviewImageGQL), "MediaImage")]
	[GraphQLField("preview", GraphQLConstants.DataType.Object, typeof(MediaPreviewImageGQL), "Model3d")]
	[GraphQLField("preview", GraphQLConstants.DataType.Object, typeof(MediaPreviewImageGQL), "Video")]
	public MediaPreviewImageGQL? Preview { get; set; }

	/// <summary>
	/// Gets or sets the current status of the media.
	/// </summary>
	/// <value>The current status of the media.</value>
	/// <remarks>The values to use are here <see cref="ProcessingStatus"/>.</remarks>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "MediaImage")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Model3d")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Video")]
	public string? Status { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the file was last updated.
	/// </summary>
	/// <value>The date and time when the file was last updated.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime, "MediaImage")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime, "Model3d")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime, "Video")]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the connection to the metafields that belong to the resource.
	/// </summary>
	/// <value>The connection to the metafields that belong to the resource.</value>
	[JsonProperty("metafields")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL), "MediaImage")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL), "Model3d")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL), "Video")]
	public Connection<MetafieldGQL>? MetafieldsConnection { get; set; }

	/// <summary>
	/// Gets or sets the list of metafields that belong to the resource.
	/// </summary>
	/// <value>The list of metafields that belong to the resource.</value>
	/// <remarks>The proxy property of the <see cref="MediaGQL.MetafieldsConnection"/>.</remarks>
	[JsonIgnore]
	public List<MetafieldGQL> Metafields
	{
		get
		{
			this.MetafieldsConnection ??= new Connection<MetafieldGQL>();

			if (this.MetafieldsConnection.Nodes is not null)
				return this.MetafieldsConnection.Nodes;

			return this.MetafieldsConnection.Nodes = [];
		}
		set
		{
			if (value is null)
			{
				this.MetafieldsConnection = null;
			}
			else
			{
				this.MetafieldsConnection ??= new Connection<MetafieldGQL>();
				this.MetafieldsConnection.Nodes = value;
			}
		}
	}

	#region MediaImage

	/// <summary>
	/// Gets or sets the image for the media.
	/// </summary>
	/// <value>The image for the media.</value>
	/// <remarks>Returns null until status is READY.</remarks>
	[JsonProperty("image")]
	[GraphQLField("image", GraphQLConstants.DataType.Object, typeof(ImageGQL), "MediaImage")]
	public ImageGQL? Image { get; set; }

	/// <summary>
	/// Gets or sets the current MIME type of the media.
	/// </summary>
	/// <value>The MIME type of the image.</value>
	[JsonProperty("mimeType")]
	[GraphQLField("mimeType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "MediaImage")]
	public string? MimeType { get; set; }

	#endregion

	#region Model3D, Video

	/// <summary>
	/// Gets or sets the current filename of the media.
	/// </summary>
	/// <value>The filename of the media.</value>
	[JsonProperty("filename")]
	[GraphQLField("filename", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Model3d")]
	[GraphQLField("filename", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Video")]
	public string? Filename { get; set; }

	#endregion
}
