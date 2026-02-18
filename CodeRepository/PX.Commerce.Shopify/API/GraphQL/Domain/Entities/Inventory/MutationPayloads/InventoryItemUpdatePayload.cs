#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'inventoryItemUpdate' mutation.
/// </summary>
[GraphQLObject(MutationName = "inventoryItemUpdate")]
public class InventoryItemUpdatePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the inventory item
	/// </summary>
	/// <value>The inventory item that was updated.</value>
	[JsonProperty("inventoryItem")]
	[GraphQLField("inventoryItem", GraphQLConstants.DataType.Object, typeof(InventoryItemGQL))]
	public InventoryItemGQL? InventoryItem { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// The ID of the inventory item to update.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ID { }

		/// <summary>
		/// Represents the properties of the inventory item.
		/// </summary>
		[GraphQLArgument("input", nameof(InventoryItemInput), allowNull: false)]
		public abstract class Input { }
	}
}
