#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type of the 'FulfillmentTrackingInfoUpdate' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentTrackingInfoUpdate")]
public class FulfillmentTrackingInfoUpdatePayload : BaseFulfillmentMutationPayload
{
	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the fulfillment.
		/// </summary>
		[GraphQLArgument("fulfillmentId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class FulfillmentId { }

		/// <summary>
		/// Represents whether the customer will be notified of this update and future updates for the fulfillment.
		/// If this field is left blank, then notifications won't be sent to the customer when the fulfillment is updated.
		/// </summary>
		[GraphQLArgument("notifyCustomer", GraphQLConstants.ScalarType.Boolean)]
		public abstract class NotifyCustomer { }

		/// <summary>
		/// Represents the tracking input for the mutation, including tracking URL, number, and company.
		/// </summary>
		[GraphQLArgument("trackingInfoInput", nameof(FulfillmentTrackingInput), allowNull: false)]
		public abstract class TrackingInfoInput { }
	}
}
