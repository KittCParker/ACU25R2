#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents links between group with a zone and the associated method definitions.
/// </summary>
[GraphQLObject(NodeName = "locationGroupZone", ConnectionName = "locationGroupZones")]
public class DeliveryLocationGroupZoneGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the zone associated to a location group.
	/// </summary>
	[JsonProperty("zone")]
	[GraphQLField("zone", GraphQLConstants.DataType.Object, typeof(DeliveryZoneGQL))]
	public DeliveryZoneGQL? Zone { get; set; }
}
