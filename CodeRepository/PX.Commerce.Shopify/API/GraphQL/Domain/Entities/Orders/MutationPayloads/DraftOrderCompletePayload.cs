using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the draftOrderComplete mutation.
/// </summary>
[GraphQLObject(MutationName = "draftOrderComplete")]
public class DraftOrderCompletePayload : MutationPayload
{
	/// <summary>
	/// Completes a draft order and creates an order.
	/// </summary>
	[JsonProperty("draftOrder")]
	[GraphQLField("draftOrder", GraphQLConstants.DataType.Object, typeof(DraftOrderDataGQL))]
	public DraftOrderDataGQL DraftOrder { get; set; }

	public class Arguments
	{
		[GraphQLArgument("paymentPending", "Boolean", true)]
		public abstract class PaymentPending { }

		[GraphQLArgument("id", "ID", false)]
		public abstract class Id { }

		[GraphQLArgument("paymentGatewayId", "ID", true)]
		public abstract class PaymentGatewayId { }

		[GraphQLArgument("sourceName", "String", true)]
		public abstract class SourceName { }
	}
}
