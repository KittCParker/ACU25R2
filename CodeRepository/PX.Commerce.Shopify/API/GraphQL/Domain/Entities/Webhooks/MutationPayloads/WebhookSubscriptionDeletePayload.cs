#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the webhookSubscriptionDelete mutation.
	/// </summary>
	[GraphQLObject(MutationName = "webhookSubscriptionDelete")]
	public class WebhookSubscriptionDeletePayload : MutationPayload
	{
		/// <summary>
		/// Gets or sets the ID of the deleted webhook subscription.
		/// </summary>
		[JsonProperty("deletedWebhookSubscriptionId")]
		[GraphQLField("deletedWebhookSubscriptionId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string? DeletedWebhookSubscriptionId { get; set; }

		/// <summary>
		/// Arguments used for the query builder.
		/// </summary>
		public class Arguments
		{
			/// <summary>
			/// The ID of the webhook subscription to delete.
			/// </summary>
			[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
			public abstract class Id { }
		}
	}
}
