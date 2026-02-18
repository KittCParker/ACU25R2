#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'inventorySetQuantities' mutation.
/// </summary>
[GraphQLObject(MutationName = "inventorySetQuantities")]
public class InventorySetQuantitiesPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the group of changes made by the operation.
	/// </summary>
	/// <value>The group of changes made by the operation.</value>
	[JsonProperty("inventoryAdjustmentGroup")]
	[GraphQLField("inventoryAdjustmentGroup", GraphQLConstants.DataType.Object, typeof(InventoryAdjustmentGroupGQL))]
	public InventoryAdjustmentGroupGQL? InventoryAdjustmentGroup { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the properties of the inventory quantities.
		/// </summary>
		[GraphQLArgument("input", nameof(InventorySetQuantitiesInput), allowNull: false)]
		public abstract class Input { }
	}
}
