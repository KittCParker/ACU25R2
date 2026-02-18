#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a region that is used to define a shipping zone.
/// </summary>
[GraphQLObject(NodeName = "deliveryProvince")]
public class DeliveryProvinceGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the code of the region.
	/// </summary>
	[JsonProperty("code")]
	[GraphQLField("code", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Code { get; set; }

	/// <summary>
	/// Gets or sets the full name of the region.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }
}
