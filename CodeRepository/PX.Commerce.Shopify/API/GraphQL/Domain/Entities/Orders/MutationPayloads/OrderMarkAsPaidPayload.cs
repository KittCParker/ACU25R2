#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the orderMarkAsPaid mutation.
/// </summary>
[GraphQLObject(MutationName = "orderMarkAsPaid")]
public class OrderMarkAsPaidPayload : MutationPayload
{
	/// <summary>
	/// The order marked as paid.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL? Order { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", nameof(OrderMarkAsPaidInput), false)]
		public abstract class Input { }
	}
}
