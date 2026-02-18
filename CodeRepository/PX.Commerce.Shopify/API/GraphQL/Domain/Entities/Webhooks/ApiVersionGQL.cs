#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// A version of the API, as defined by Shopify API version. Versions are commonly referred to by their handle (for example, 2027-04).
	/// </summary>
	[GraphQLObject(NodeName = "ApiVersion")]
	public class ApiVersionGQL : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the human-readable name of the version.
		/// </summary>
		[JsonProperty("displayName")]
		[GraphQLField("displayName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string? DisplayName { get; set; }

		/// <summary>
		/// Gets or sets the unique identifier of an ApiVersion. All supported API versions have a date-based (YYYY-MM) or unstable handle.
		/// </summary>
		[JsonProperty("handle")]
		[GraphQLField("handle", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string? Handle { get; set; }

		/// <summary>
		/// Whether the version is actively supported by Shopify. Supported API versions are guaranteed to be stable.
		/// Unsupported API versions include unstable, release candidate, and end-of-life versions that are marked as unsupported.
		/// For more information, refer to <see href="https://shopify.dev/docs/api/usage/versioning">Shopify versioning</see>.
		/// </summary>
		[JsonProperty("supported")]
		[GraphQLField("supported", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool Supported { get; set; }
	}
}
