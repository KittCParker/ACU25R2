#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the OrderDelete mutation.
/// </summary>
[GraphQLObject(MutationName = "orderDelete")]
public class OrderDeletePayload : MutationPayload
{
	/// <summary>
	/// Deletes a order.
	/// </summary>
	[JsonProperty("deletedId")]
	[GraphQLField("deletedId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? DeletedId { get; set; }

	public class Arguments
	{
		[GraphQLArgument("orderId", GraphQLConstants.ScalarType.ID, false)]
		public abstract class OrderId { }
	}
}
