#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the webhookSubscriptionCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "webhookSubscriptionCreate")]
	public class WebhookSubscriptionCreatePayload : MutationPayload
	{
		/// <summary>
		/// Gets or sets the webhook subscription that was created.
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
			/// The type of event that triggers the webhook.
			/// <see href="https://shopify.dev/docs/api/webhooks?reference=graphql#list-of-topics">Click here for the full list of possible topics</see>.
			/// </summary>
			[GraphQLArgument("topic", "WebhookSubscriptionTopic", false)]
			public abstract class Topic { }

			/// <inheritdoc cref="WebhookSubscriptionInput"/>
			[GraphQLArgument("webhookSubscription", nameof(WebhookSubscriptionInput), false)]
			public abstract class Input { }
		}
	}
}
