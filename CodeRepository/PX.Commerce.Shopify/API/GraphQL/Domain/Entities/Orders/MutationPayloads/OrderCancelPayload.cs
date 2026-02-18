#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Cancels an order.
/// </summary>
[GraphQLObject(MutationName = "orderCancel")]
public class OrderCancelPayload : MutationPayload
{
	/// <summary>
	/// The job that asynchronously cancels the order.
	/// </summary>
	[JsonProperty("job")]
	[GraphQLField("job", GraphQLConstants.DataType.Object, typeof(JobGQL))]
	public JobGQL? Job { get; set; }

	///<inheritdoc/>
	[JsonProperty("orderCancelUserErrors")]
	[GraphQLField("orderCancelUserErrors", GraphQLConstants.DataType.Object, typeof(MutationUserError))]
	public override IEnumerable<MutationUserError>? UserErrors { get; set; }

	public class Arguments
	{
		[GraphQLArgument("notifyCustomer", GraphQLConstants.ScalarType.Boolean, true)]
		public abstract class NotifyCustomer { }

		[GraphQLArgument("orderId", GraphQLConstants.ScalarType.ID, false)]
		public abstract class OrderId { }

		[GraphQLArgument("reason", nameof(OrderCancelReason), false)]
		public abstract class Reason { }

		[GraphQLArgument("refund", GraphQLConstants.ScalarType.Boolean, false)]
		public abstract class Refund { }

		[GraphQLArgument("restock", GraphQLConstants.ScalarType.Boolean, false)]
		public abstract class Restock { }

		[GraphQLArgument("staffNote", GraphQLConstants.ScalarType.String, false)]
		public abstract class StaffNote { }
	}
}
