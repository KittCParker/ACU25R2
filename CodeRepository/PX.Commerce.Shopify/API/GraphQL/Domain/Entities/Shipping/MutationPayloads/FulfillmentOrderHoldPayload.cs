#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type for 'FulfillmentOrderHold' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentOrderHold")]
public class FulfillmentOrderHoldPayload : BaseFulfillmentOrderMutationPayload
{
	/// <summary>
	/// Gets or sets the remaining fulfillment order containing the line items to which the hold wasn't applied, if specific line items were specified to be placed on hold.
	/// </summary>
	[JsonProperty("remainingFulfillmentOrder")]
	[GraphQLField("remainingFulfillmentOrder", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderGQL))]
	public FulfillmentOrderGQL? RemainingFulfillmentOrder { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the fulfillment order to mark as open.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class Id { }

		/// <summary>
		/// Represents the details of the fulfillment hold applied on the fulfillment order.
		/// </summary>
		[GraphQLArgument("fulfillmentHold", nameof(FulfillmentOrderHoldInput), allowNull: false)]
		public abstract class Input { }
	}
}

