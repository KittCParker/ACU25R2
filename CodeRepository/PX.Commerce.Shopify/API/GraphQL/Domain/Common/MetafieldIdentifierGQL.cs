#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an metafield identifier.
/// </summary>
public class MetafieldIdentifierGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the metafield key.
	/// </summary>
	/// <value>The metafield key.</value>
	[JsonProperty("key")]
	[GraphQLField("key", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Key { get; set; }

	/// <summary>
	/// Gets or sets the metafield namespace.
	/// </summary>
	/// <value>The metafield namespace.</value>
	[JsonProperty("namespace")]
	[GraphQLField("namespace", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Namespace { get; set; }

	/// <summary>
	/// Gets or sets the unique ID of the resource that the metafield is attached to.
	/// </summary>
	/// <value>The unique ID of the resource that the metafield is attached to.</value>
	[JsonProperty("ownerId")]
	[GraphQLField("ownerId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? OwnerId { get; set; }
}
