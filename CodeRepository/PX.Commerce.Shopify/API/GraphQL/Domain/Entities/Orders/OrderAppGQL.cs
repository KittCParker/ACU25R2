#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The application that created the order.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "App")]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderAppGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// The name of the application.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }
}
