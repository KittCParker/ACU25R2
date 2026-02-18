#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type for 'fulfillmentOrderReleaseHold' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentOrderReleaseHold")]
public class FulfillmentOrderReleaseHoldPayload : BaseFulfillmentOrderMutationPayload
{
	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents a configurable ID used to track the automation system releasing this hold.
		/// </summary>
		[GraphQLArgument("externalId", GraphQLConstants.ScalarType.String)]
		public abstract class ExternalId { }

		/// <summary>
		/// Represents the ID of the fulfillment order for which to release the fulfillment hold.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class Id { }
	}
}
