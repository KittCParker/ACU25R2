using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the orderOpen mutation.
/// </summary>
[GraphQLObject(MutationName = "orderOpen")]
public class OrderOpenPayload : MutationPayload
{
	/// <summary>
	/// The opened order.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL Order { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "OrderOpenInput", false)]
		public abstract class Input { }
	}
}
