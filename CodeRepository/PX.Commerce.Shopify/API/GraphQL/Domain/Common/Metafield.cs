using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Metafields enable you to attach additional information to a Shopify resource, such as a Product or a Collection. 
/// </summary>
[Description("Metafield")]
[GraphQLObject(TypeNameInNodeInterface = "Metafield")]
public class MetafieldGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// The data stored in the resource, represented as a digest.
	/// </summary>
	[JsonProperty("compareDigest", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("compareDigest", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string CompareDigest { get; set; }

	/// <summary>
	/// The date and time when the metafield was created.
	/// </summary>
	[JsonProperty("createdAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// The date and time when the metafield was updated.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// The ID of the corresponding resource in the REST Admin API.
	/// </summary>
	[JsonProperty("legacyResourceId", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.UnsignedInt64)]
	public long? LegacyResourceId { get; set; }

	/// <summary>
	/// The description of the metafield.
	/// </summary>
	[JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[Obsolete($"Shopify have deprecated the field in 2025-07. A new field {nameof(MetafieldDefintionGQL.Description)} should be used insted.")]
	public string Description { get; set; }

	/// <summary>
	/// The key name of the metafield. Required when creating but optional when updating.
	/// </summary>
	[JsonProperty("key", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("key", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Key { get; set; }

	/// <summary>
	/// A container for a group of metafields. Grouping metafields within a namespace prevents your metafields from conflicting with other metafields that have the same key name.
	/// </summary>
	[JsonProperty("namespace", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("namespace", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Namespace { get; set; }

	/// <summary>
	/// The type of resource that the metafield is attached to.
	/// </summary>
	[JsonProperty("ownerType", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("ownerType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string OwnerType { get; set; }

	/// <summary>
	/// The data to store in the metafield. The data is always stored as a string, regardless of the metafield's type.
	/// </summary>
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Value { get; set; }

	/// <summary>
	/// The type of data that the metafield stores in the value field. See the list of supported types.
	/// </summary>
	[JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("type", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Type { get; set; }

	/// <summary>
	/// Gets or sets the owner identifier the metafield belongs to.
	/// </summary>
	[JsonIgnore]
	public string OwnerId { get; set; }
}
