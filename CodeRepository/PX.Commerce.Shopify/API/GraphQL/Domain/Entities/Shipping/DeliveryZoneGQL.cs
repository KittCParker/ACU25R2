#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a group of countries that have the same shipping rates.
/// </summary>
[GraphQLObject(NodeName = "deliveryZone")]
public class DeliveryZoneGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets collection of countries within the zone.
	/// </summary>
	[JsonProperty("countries")]
	[GraphQLField("countries", GraphQLConstants.DataType.Object, typeof(DeliveryCountryGQL))]
	public IEnumerable<DeliveryCountryGQL>? Countries { get; set; }

	/// <summary>
	/// Gets or sets the name of the zone.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }
}
