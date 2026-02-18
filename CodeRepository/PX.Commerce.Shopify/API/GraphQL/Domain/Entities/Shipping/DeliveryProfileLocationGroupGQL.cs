#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents links between location group with zones. Both are associated to a delivery profile.
/// </summary>
[GraphQLObject(NodeName = "profileLocationGroup", ConnectionName = "profileLocationGroups")]
public class DeliveryProfileLocationGroupGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the applicable zones associated to the specified location group.
	/// </summary>
	[JsonProperty("locationGroupZones")]
	[GraphQLField("locationGroupZones", GraphQLConstants.DataType.Connection, typeof(DeliveryLocationGroupZoneGQL))]
	public Connection<DeliveryLocationGroupZoneGQL>? LocationGroup { get; set; }
}
