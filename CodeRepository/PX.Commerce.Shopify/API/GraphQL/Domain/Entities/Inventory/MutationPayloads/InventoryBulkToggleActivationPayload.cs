#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'inventoryBulkToggleActivation' mutation.
/// </summary>
[GraphQLObject(MutationName = "inventoryBulkToggleActivation")]
public class InventoryBulkToggleActivationPayload : MutationPayload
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
		[GraphQLArgument("inventoryItemId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class InventoryItemId { }

		/// <summary>
		/// Represents the properties of the inventory item.
		/// </summary>
		[GraphQLArgument("inventoryItemUpdates", $"[{nameof(InventoryBulkToggleActivationInput)}!]", allowNull: false)]
		public abstract class InventoryItemUpdates { }
	}
}
