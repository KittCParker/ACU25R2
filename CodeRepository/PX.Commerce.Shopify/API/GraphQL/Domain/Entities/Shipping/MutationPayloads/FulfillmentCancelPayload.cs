#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type of the 'fulfillmentCancel' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentCancel")]
public class FulfillmentCancelPayload : BaseFulfillmentMutationPayload
{
	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// The ID of the fulfillment to be canceled.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class Id { }
	}
}
