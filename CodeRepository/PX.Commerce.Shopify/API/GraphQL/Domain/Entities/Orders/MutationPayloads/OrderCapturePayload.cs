#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Captures payment for an authorized transaction on an order. An order can only be captured if it has a successful authorization transaction.
/// Capturing an order will claim the money reserved by the authorization. orderCapture can be used to capture multiple times as long as the OrderTransaction is multi-capturable.
/// To capture a partial payment, the included amount value should be less than the total order amount. Multi-capture is available only to stores on a Shopify Plus plan.
/// </summary>
[GraphQLObject(MutationName = "orderCapture")]
public class OrderCapturePayload : MutationPayload
{
	/// <summary>
	/// The created capture transaction.
	/// </summary>
	[JsonProperty("transaction")]
	[GraphQLField("transaction", GraphQLConstants.DataType.Object, typeof(OrderTransactionGQL))]
	public OrderTransactionGQL OrderTransaction { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", nameof(OrderCaptureInput), false)]
		public abstract class Input { }
	}
}
