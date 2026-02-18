#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the WebhookSubscriptionUpdate mutation.
/// </summary>
[GraphQLObject(MutationName = "webhookSubscriptionUpdate")]
public class WebhookSubscriptionUpdatePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the webhook subscription to update.
	/// </summary>
	[JsonProperty("webhookSubscription")]
	[GraphQLField("webhookSubscription", GraphQLConstants.DataType.Object, typeof(WebhookSubscriptionDataGQL))]
	public WebhookSubscriptionDataGQL? WebhookSubscription { get; set; }

	/// <summary>
	/// Arguments used for the query builder.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// The ID of the webhook subscription to update.
		/// </summary>
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
		public abstract class Id { }

		/// <inheritdoc cref="WebhookSubscriptionInput"/>
		[GraphQLArgument("webhookSubscription", nameof(WebhookSubscriptionInput), false)]
		public abstract class Input { }
	}
}
