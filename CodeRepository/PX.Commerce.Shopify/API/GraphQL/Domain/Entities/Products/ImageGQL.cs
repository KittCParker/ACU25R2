#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an image.
/// </summary>
public class ImageGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the word or phrase to share the nature or contents of an image.
	/// </summary>
	/// <value>The word or phrase to share the nature or contents of an image.</value>
	[JsonProperty("altText")]
	[GraphQLField("altText", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? AltText { get; set; }

	/// <summary>
	/// Gets or sets the metafields associated with a Shopify resource.
	/// </summary>
	/// <value>The metafields associated with a Shopify resource.</value>
	/// <remarks>The proxy property of the <see cref="ImageGQL.MetafieldsConnection"/>.</remarks>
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

	/// <summary>
	/// Gets or sets the connection to metafields that a merchant associates with a Shopify resource.
	/// </summary>
	/// <value>The connection to metafields.</value>
	[JsonProperty("metafields")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL))]
	public Connection<MetafieldGQL>? MetafieldsConnection { get; set; }

	/// <summary>
	/// Gets or sets the location of the image as a URL.
	/// </summary>
	/// <value>The location of the image as a URL.</value>
	[JsonProperty("url")]
	[GraphQLField("url", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Url { get; set; }
}
