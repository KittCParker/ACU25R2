#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the return type for 'fulfillmentOrderCancel' mutation.
/// </summary>
[GraphQLObject(MutationName = "fulfillmentOrderCancel")]
public class FulfillmentOrderCancelPayload : BaseFulfillmentOrderMutationPayload
{
	/// <summary>
	/// Gets or sets the fulfillment order that was created to replace the canceled fulfillment order.
	/// </summary>
	[JsonProperty("replacementFulfillmentOrder")]
	[GraphQLField("replacementFulfillmentOrder", GraphQLConstants.DataType.Object, typeof(FulfillmentOrderGQL))]
	public FulfillmentOrderGQL? ReplacementFulfillmentOrder { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the fulfillment to be canceled.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class Id { }
	}
}

