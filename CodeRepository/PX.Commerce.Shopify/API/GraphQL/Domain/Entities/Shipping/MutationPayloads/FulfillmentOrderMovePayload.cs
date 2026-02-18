#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;
/// <summary>
/// Represents the return type for 'fulfillmentOrderMove' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentOrderMove")]
public class FulfillmentOrderMovePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the fulfillment order which now contains the moved line items and is assigned to the destination location.
	/// If the original fulfillment order doesn't have any line items which are fully or partially fulfilled, the original fulfillment order will be moved to the new location. However if this isn't the case, the moved fulfillment order will differ from the original one.
	/// </summary>
	[JsonProperty("movedFulfillmentOrder")]
	[GraphQLField("movedFulfillmentOrder", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderGQL))]
	public FulfillmentOrderGQL? MovedFulfillmentOrder { get; set; }

	/// <summary>
	/// Gets or sets the final state of the original fulfillment order.
	/// As a result of the move operation, the original fulfillment order might be moved to the new location or remain in the original location.The original fulfillment order might have the same status or be closed.
	/// </summary>
	[JsonProperty("originalFulfillmentOrder")]
	[GraphQLField("originalFulfillmentOrder", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderGQL))]
	public FulfillmentOrderGQL? OriginalFulfillmentOrder { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the fulfillment order to be moved.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class Id { }

		/// <summary>
		/// Represents the ID of the location where the fulfillment order will be moved.
		/// </summary>
		[GraphQLArgument("newLocationId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class NewLocationId { }

		/// <summary>
		/// Represents the fulfillment order line items to be moved. If left blank, all unfulfilled line items belonging to the fulfillment order are moved.
		/// </summary>
		[GraphQLArgument("fulfillmentOrderLineItems", $"[{nameof(FulfillmentOrderLineItemInput)}!]")]
		public abstract class Input { }
	}
}
