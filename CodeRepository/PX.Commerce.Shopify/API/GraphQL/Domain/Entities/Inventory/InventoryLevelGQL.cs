#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory level.
/// </summary>
[GraphQLObject(NodeName = "inventoryLevel")]
public class InventoryLevelGQL : BCAPIEntity, INode
{
	/// <summary>
	/// Represents arguments for the query.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the location for which the inventory level is requested.
		/// </summary>
		[GraphQLArgument("locationId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class LocationId { }
	}

	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the inventory item associated with the inventory level.
	/// </summary>
	/// <value>The inventory item associated with the inventory level.</value>
	[JsonProperty("item")]
	[GraphQLField("item", GraphQLConstants.DataType.Object, typeof(InventoryItemGQL))]
	public InventoryItemGQL? InventoryItem { get; set; }

	/// <summary>
	/// Gets or sets the location associated with the inventory level.
	/// </summary>
	/// <value>The location associated with the inventory level.</value>
	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(LocationGQL))]
	public LocationGQL? Location { get; set; }

	/// <summary>
	/// Gets or sets the quantities for the requested names.
	/// </summary>
	/// <value>The quantities for the requested names.</value>
	[JsonProperty("quantities")]
	[GraphQLField("quantities", GraphQLConstants.DataType.Object, typeof(InventoryQuantityGQL), argumentRequired:true)]
	public IEnumerable<InventoryQuantityGQL>? Quantities { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the inventory level was last updated.
	/// </summary>
	/// <value>The date and time when the inventory level was last updated.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// For export only
	/// The name of quantities to be changed. The only accepted values are: available or on_hand.
	/// </summary>
	[JsonIgnore]
	public string InventoryChangeName { get; set; } = InventoryChangeTypeName.Available;

	/// <summary>
	/// For export only
	/// Skip the compare quantity check in the quantities field.
	/// </summary>
	[JsonIgnore]
	public bool IgnoreCompareQuantity { get; set; } = true;

	/// <summary>
	/// For export only
	/// The reason for the quantity changes.
	/// </summary>
	[JsonIgnore]
	public string InventoryChangeReason { get; set; } = InventorySetQuantitiesReason.Correction;
}
