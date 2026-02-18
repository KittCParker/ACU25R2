#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the OrderCreate mutation.
/// </summary>
[GraphQLObject(MutationName = "orderCreate")]
public class OrderCreatePayload : MutationPayload
{
	/// <summary>
	/// The created Order.
	/// </summary>
	[JsonProperty("order")]
	[GraphQLField("order", GraphQLConstants.DataType.Object, typeof(OrderDataGQL))]
	public OrderDataGQL Order { get; set; }

	/// <inheritdoc/>
	public class Arguments
	{
		[GraphQLArgument("options", nameof(OrderCreateOptionsInput))]
		public abstract class Options { }

		[GraphQLArgument("order", nameof(OrderCreateOrderInput), false)]
		public abstract class Order { }
	}
}
