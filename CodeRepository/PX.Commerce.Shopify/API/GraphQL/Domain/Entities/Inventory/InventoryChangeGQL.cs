#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory change.
/// </summary>
public class InventoryChangeGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the amount by which the inventory quantity was changed.
	/// </summary>
	/// <value>The amount by which the inventory quantity was changed.</value>
	[JsonProperty("delta")]
	[GraphQLField("delta", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int Delta { get; set; }

	/// <summary>
	/// Gets or sets the inventory item associated with this inventory change.
	/// </summary>
	/// <value>The inventory item associated with this inventory change.</value>
	[JsonProperty("item")]
	[GraphQLField("item", GraphQLConstants.DataType.Object, typeof(InventoryItemGQL))]
	public InventoryItemGQL? Item { get; set; }

	/// <summary>
	/// Gets or sets the URI that represents what the inventory quantity change was applied to.
	/// </summary>
	/// <value>The URI that represents what the inventory quantity change was applied to.</value>
	[JsonProperty("ledgerDocumentUri")]
	[GraphQLField("ledgerDocumentUri", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? LedgerDocumentUri { get; set; }

	/// <summary>
	/// Gets or sets the location associated with this inventory change.
	/// </summary>
	/// <value>The location associated with this inventory change.</value>
	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(LocationGQL))]
	public LocationGQL? Location { get; set; }

	/// <summary>
	/// Gets or sets the name of the inventory quantity that was changed.
	/// </summary>
	/// <value>The name of the inventory quantity that was changed.</value>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the quantity of named inventory after the change.
	/// </summary>
	/// <value>The quantity of named inventory after the change.</value>
	[JsonProperty("quantityAfterChange")]
	[GraphQLField("quantityAfterChange", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int? QuantityAfterChange { get; set; }
}
