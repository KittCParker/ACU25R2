using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the orderUpdate mutation.
/// </summary>
[GraphQLObject(MutationName = "orderUpdate")]
public class OrderUpdatePayload : MutationPayload
{
	/// <summary>
	/// The updated order.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL Order { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "OrderInput", false)]
		public abstract class Input { }
	}
}
