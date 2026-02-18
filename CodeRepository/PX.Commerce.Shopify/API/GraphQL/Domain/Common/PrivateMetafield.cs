using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Private metafields represent custom metadata that is attached to a resource. Private metafields are accessible only by the application that created them and only from the GraphQL Admin API.
	/// An application can create a maximum of 10 private metafields per shop resource.
	/// </summary>
	[Obsolete("As of API update 2025-01 this class is no longer supported by Shopify. This class will be removed in 2025R2.")]
	public class PrivateMetafield
	{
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
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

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
		/// The data to store in the metafield. The data is always stored as a string, regardless of the metafield's type.
		/// </summary>
		[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Value { get; set; }

		/// <summary>
		/// Represents the private metafield value type.
		/// </summary>
		[JsonProperty("valueType", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("valueType", GraphQLConstants.DataType.Enum, GraphQLConstants.ScalarType.String)]
		public PrivateMetafieldValueType ValueType { get; set; }
	}
}
