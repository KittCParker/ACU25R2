using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the orderClose mutation.
/// </summary>
[GraphQLObject(MutationName = "orderClose")]
public class OrderClosePayload : MutationPayload
{
	/// <summary>
	/// The closed order.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL Order { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "OrderCloseInput", false)]
		public abstract class Input { }
	}
}
