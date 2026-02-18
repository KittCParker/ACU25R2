#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for the metafieldsDelete mutation.
/// </summary>
public class MetafieldIdentifierInput
{
	/// <summary>
	/// Gets or sets the unique identifier for a metafield within its namespace.
	/// </summary>
	/// <value>The unique identifier for a metafield within its namespace.</value>
	[JsonProperty("key", Required = Required.Always)]
	[GraphQLField("key", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Key { get; set; }

	/// <summary>
	/// Gets or sets the metafield namespace.
	/// </summary>
	/// <value>The metafield namespace.</value>
	[JsonProperty("namespace", Required = Required.Always)]
	[GraphQLField("namespace", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Namespace { get; set; }

	/// <summary>
	/// Gets or sets the metafield owner globally-unique identifier.
	/// </summary>
	/// <value>The metafield owner globally-unique identifier.</value>
	[JsonProperty("ownerId", Required = Required.Always)]
	[GraphQLField("ownerId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? OwnerId { get; set; }
}
