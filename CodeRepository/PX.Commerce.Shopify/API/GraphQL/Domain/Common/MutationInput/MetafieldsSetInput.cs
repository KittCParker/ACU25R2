#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for the metafieldsSet mutation.
/// </summary>
public class MetafieldsSetInput : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the value obtained from a previous query.
	/// </summary>
	/// <value>The value obtained from a previous query.</value>
	/// <remarks>Provide this with updates to ensure the metafield is modified safely.</remarks>
	[JsonProperty("compareDigest", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("compareDigest", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CompareDigest { get; set; }

	/// <summary>
	/// Gets or sets the unique identifier for a metafield within its namespace.
	/// </summary>
	/// <value>The unique identifier for a metafield within its namespace.</value>
	[JsonProperty("key", Required = Required.Always)]
	[GraphQLField("key", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Key { get; set; }

	/// <summary>
	/// Gets or sets the container for a group of metafields that the metafield is or will be associated with.
	/// </summary>
	/// <value>The container for a group of metafields that the metafield is or will be associated with.</value>
	/// <remarks>Used in tandem with <see cref="Key"/> to lookup a metafield on a resource, preventing conflicts with other metafields with the same <see cref="Key"/>.
	/// If omitted the app-reserved namespace will be used.
	/// Must be 3-255 characters long and can contain alphanumeric, hyphen, and underscore characters.</remarks>
	[JsonProperty("namespace", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("namespace", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Namespace { get; set; }

	/// <summary>
	/// Gets or sets the metafield owner globally-unique identifier.
	/// </summary>
	/// <value>The metafield owner globally-unique identifier.</value>
	[JsonProperty("ownerId", Required = Required.Always)]
	[GraphQLField("ownerId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? OwnerId { get; set; }

	/// <summary>
	/// Gets or sets the type of data that is stored in the metafield.
	/// </summary>
	/// <value>The type of data that is stored in the metafield</value>
	/// <remarks>The type must be one of the <see cref="MetafieldTypeGQL"/>.</remarks>
	[JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("type", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Type { get; set; }

	/// <summary>
	/// Gets or sets the data stored in the metafield.
	/// </summary>
	/// <value>The data stored in the metafield.</value>
	[JsonProperty("value", Required = Required.Always)]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Value { get; set; }
}
