#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type of the 'fulfillmentCreate' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentCreate")]
public class FulfillmentCreatePayload : BaseFulfillmentMutationPayload
{
	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the input fields used to create a fulfillment from fulfillment orders.
		/// </summary>
		[GraphQLArgument("fulfillment", nameof(FulfillmentInput), allowNull: false)]
		public abstract class Input { }

		/// <summary>
		/// Represents an optional message for the fulfillment request.
		/// </summary>
		[GraphQLArgument("message", GraphQLConstants.ScalarType.String)]
		public abstract class Message { }
	}
}
