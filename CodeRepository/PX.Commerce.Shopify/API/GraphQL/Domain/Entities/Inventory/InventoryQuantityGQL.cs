#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory quantity.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "InventoryQuantity")]
public class InventoryQuantityGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the name that identifies the inventory quantity.
	/// </summary>
	/// <value>The name that identifies the inventory quantity.</value>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the quantity for the quantity name.
	/// </summary>
	/// <value>The quantity for the quantity name.</value>
	[JsonProperty("quantity")]
	[GraphQLField("quantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int Quantity { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the quantity was last updated.
	/// </summary>
	/// <value>The date and time when the quantity was last updated.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the Inventory Item Id
	/// </summary>
	[JsonIgnore]
	public string? InventoryItemId { get; set; }

	/// <summary>
	/// Gets or sets the Inventory Location Id
	/// </summary>
	[JsonIgnore]
	public string? LocationId { get; set; }

	/// <summary>
	/// Gets or sets the Compare Quantity number
	/// </summary>
	[JsonIgnore]
	public int? CompareQuantity { get; set; }
}
