#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the location where the physical good resides.
/// </summary>
[GraphQLObject(NodeName = "location", ConnectionName = "locations")]
public class LocationGQL : BCAPIEntity, INode, ILocation
{
	/// <summary>
	/// Represents arguments for the query.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Whether to include the locations that are deactivated.
		/// </summary>
		[GraphQLArgument("includeInactive", GraphQLConstants.ScalarType.Boolean)]
		public abstract class IncludeInactive { }
	}

	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Whether this location can be reactivated.
	/// </summary>
	[JsonProperty("activatable")]
	[GraphQLField("activatable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool Activatable { get; set; }

	/// <summary>
	/// The address of this location.
	/// </summary>
	[JsonProperty("address")]
	[GraphQLField("address", GraphQLConstants.DataType.Object, typeof(LocationAddressGQL))]
	public LocationAddressGQL? Address { get; set; }

	/// <summary>
	/// Whether the location address has been verified.
	/// </summary>
	[JsonProperty("addressVerified")]
	[GraphQLField("addressVerified", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool AddressVerified { get; set; }

	/// <summary>
	/// Whether this location can be deactivated.
	/// </summary>
	[JsonProperty("deactivatable")]
	[GraphQLField("deactivatable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool Deactivatable { get; set; }

	/// <summary>
	/// The date and time (ISO 8601 format) that the location was deactivated at. For example, 3:30 pm on September 7, 2019 in the time zone of UTC (Universal Time Coordinated) is represented as "2019-09-07T15:50:00Z".
	/// </summary>
	[JsonProperty("deactivatedAt")]
	[GraphQLField("deactivatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? DeactivatedAt { get; set; }

	/// <summary>
	/// Whether this location can be deleted.
	/// </summary>
	[JsonProperty("deletable")]
	[GraphQLField("deletable", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool Deletable { get; set; }

	/// <summary>
	/// Whether this location can fulfill online orders.
	/// </summary>
	[JsonProperty("fulfillsOnlineOrders")]
	[GraphQLField("fulfillsOnlineOrders", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool FulfillsOnlineOrders { get; set; }

	/// <summary>
	/// Whether this location has active inventory.
	/// </summary>
	[JsonProperty("hasActiveInventory")]
	[GraphQLField("hasActiveInventory", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool HasActiveInventory { get; set; }

	/// <summary>
	/// Whether this location has orders that need to be fulfilled.
	/// </summary>
	[JsonProperty("hasUnfulfilledOrders")]
	[GraphQLField("hasUnfulfilledOrders", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool HasUnfulfilledOrders { get; set; }

	/// <summary>
	/// Whether the location is active.
	/// </summary>
	[JsonProperty("isActive")]
	[GraphQLField("isActive", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? Active { get; set; }

	/// <summary>
	/// The name of the location.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// The ID of the corresponding resource in the REST Admin API.
	/// </summary>
	[JsonProperty("legacyResourceId")]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.UnsignedInt64)]
	public ulong? LegacyResourceId { get; set; }

	/// <summary>
	/// Whether this location is used for calculating shipping rates. In multi-origin shipping mode, this flag is ignored.
	/// </summary>
	[JsonProperty("shipsInventory")]
	[GraphQLField("shipsInventory", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool ShipsInventory { get; set; }
}
