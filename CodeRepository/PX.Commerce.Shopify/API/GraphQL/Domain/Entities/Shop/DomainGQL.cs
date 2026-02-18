#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the primary domain of the shop's online store.
/// </summary>
public class DomainGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the host name of the domain. For example, example.com.
	/// </summary>
	[JsonProperty("host")]
	[GraphQLField("host", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Host { get; set; }
}
