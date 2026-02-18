#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents A shipping profile.
/// In Shopify, a shipping profile is a set of shipping rates scoped to a set of products or variants that can be shipped from selected locations to zones.
/// </summary>
/// <see href="https://shopify.dev/docs/apps/build/purchase-options/deferred/delivery-and-deferment/build-delivery-profiles"/>
[GraphQLObject(NodeName = "deliveryProfile", ConnectionName = "deliveryProfiles")]
public class DeliveryProfileGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the number of active shipping rates for the profile.
	/// </summary>
	[JsonProperty("activeMethodDefinitionsCount")]
	[GraphQLField("activeMethodDefinitionsCount", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int ActiveMethodDefinitionsCount { get; set; }

	/// <summary>
	/// Gets or sets the number of active shipping rates for the profile.
	/// </summary>
	[JsonProperty("default")]
	[GraphQLField("default", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IsDefault { get; set; }

	/// <summary>
	/// Gets or sets the name of the delivery profile.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the number of countries with active rates to deliver to.
	/// </summary>
	[JsonProperty("zoneCountryCount")]
	[GraphQLField("zoneCountryCount", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int ZoneCountryCount { get; set; }

	/// <summary>
	/// Gets or sets the location groups and associated zones using this profile.
	/// </summary>
	[JsonProperty("profileLocationGroups")]
	[GraphQLField("profileLocationGroups", GraphQLConstants.DataType.Object, typeof(DeliveryProfileLocationGroupGQL))]
	public IEnumerable<DeliveryProfileLocationGroupGQL>? LocationGroup { get; set; }
}
