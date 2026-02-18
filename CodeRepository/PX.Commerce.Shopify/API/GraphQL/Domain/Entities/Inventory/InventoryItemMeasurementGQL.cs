#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory item measurement.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "InventoryItemMeasurement")]
public class InventoryItemMeasurementGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the weight of the inventory item.
	/// </summary>
	/// <value>The weight of the inventory item.</value>
	[JsonProperty("weight")]
	[GraphQLField("weight", GraphQLConstants.DataType.Object, typeof(WeightGQL))]
	public WeightGQL? Weight { get; set; } = new();

	/// <summary>
	/// Defines if the instance is empty.
	/// </summary>
	[JsonIgnore]
	public bool IsEmpty => string.IsNullOrWhiteSpace(this.Id) && this.Weight!.IsEmpty;
}
