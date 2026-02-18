#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory adjustment group.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "InventoryAdjustmentGroup")]
public class InventoryAdjustmentGroupGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the set of inventory quantity changes that occurred in the inventory event.
	/// </summary>
	/// <value>The set of inventory quantity changes that occurred in the inventory event.</value>
	[JsonProperty("changes")]
	[GraphQLField("changes", GraphQLConstants.DataType.Object, typeof(InventoryChangeGQL))]
	public IEnumerable<InventoryChangeGQL>? Changes { get; set; }

	/// <summary>
	/// Gets or sets the date and time the inventory adjustment group was created.
	/// </summary>
	/// <value>The date and time the inventory adjustment group was created.</value>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the reason for the group of adjustments.
	/// </summary>
	/// <value>The reason for the group of adjustments.</value>
	[JsonProperty("reason")]
	[GraphQLField("reason", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Reason { get; set; }

	/// <summary>
	/// Gets or sets the freeform URI that represents why the inventory change happened.
	/// </summary>
	/// <value>The freeform URI that represents why the inventory change happened.</value>
	[JsonProperty("referenceDocumentUri")]
	[GraphQLField("referenceDocumentUri", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? ReferenceDocumentUri { get; set; }
}
