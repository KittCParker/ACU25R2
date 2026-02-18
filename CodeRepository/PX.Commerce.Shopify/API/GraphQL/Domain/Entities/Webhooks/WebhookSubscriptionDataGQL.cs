#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents a webhook subscription, which is a persisted data object created by an app using GraphQL Admin API.
	/// It describes the topic that the app wants to receive, and a destination where Shopify should send webhooks of the specified topic.
	/// When an event for a given topic occurs, the webhook subscription sends a relevant payload to the destination.
	/// Learn more about the <see href="https://shopify.dev/docs/apps/build/webhooks"> webhooks system </see>.
	/// </summary>
	[GraphQLObject(NodeName = "webhookSubscription", ConnectionName = "webhookSubscriptions")]
	public class WebhookSubscriptionDataGQL : BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string? Id { get; set; }

		/// <summary>
		/// Gets or sets the API version of the webhook subscription.
		/// </summary>
		[JsonProperty("apiVersion")]
		[GraphQLField("apiVersion", GraphQLConstants.DataType.Object, typeof(ApiVersionGQL))]
		public ApiVersionGQL? ApiVersion { get; set; }

		/// <summary>
		/// Gets or sets the creation date and time of the webhook subscription.
		/// </summary>
		[JsonProperty("createdAt")]
		[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
		public DateTime? CreatedAt { get; set; }

		/// <summary>
		/// Gets or sets the endpoint to which the webhook subscription will send events.
		/// </summary>
		[JsonProperty("endpoint")]
		[GraphQLField("endpoint", GraphQLConstants.DataType.Object, typeof(WebhookSubscriptionEndpoint))]
		public WebhookSubscriptionEndpoint? Endpoint { get; set; }

		/// <summary>
		/// Gets or sets the filter of the webhook subscription.
		/// A constraint specified using search syntax that ensures only webhooks that match the specified filter are emitted.
		/// </summary>
		[JsonProperty("filter")]
		[GraphQLField("filter", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string? Filter { get; set; }

		/// <summary>
		/// Gets or sets the <see cref="WebhookSubscriptionFormat"/> of the webhook subscription.
		/// </summary>
		[JsonProperty("format")]
		[GraphQLField("format", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string? Format { get; set; }

		/// <summary>
		/// Gets or sets the fields to include in the webhook subscription.
		/// An optional array of top-level resource fields that should be serialized and sent in the webhook message.
		/// If null, then all fields will be sent.
		/// </summary>
		[JsonProperty("includeFields")]
		[GraphQLField("includeFields", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public IEnumerable<string>? IncludeFields { get; set; }

		/// <summary>
		/// Gets or sets the legacy resource ID of the webhook subscription.
		/// </summary>
		[JsonProperty("legacyResourceId")]
		[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.UnsignedInt64)]
		public long? LegacyResourceId { get; set; }

		/// <summary>
		/// Gets or sets the metafield namespaces of the webhook subscription.
		/// </summary>
		[JsonProperty("metafieldNamespaces")]
		[GraphQLField("metafieldNamespaces", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public IEnumerable<string>? MetafieldNamespaces { get; set; }

		/// <summary>
		/// Gets or sets the type of event that triggers the webhook.
		/// The topic determines when the webhook subscription sends a webhook, as well as what class of data object that webhook contains.
		/// <see href="https://shopify.dev/docs/api/webhooks?reference=graphql#list-of-topics">Click here for the full list of possible topics</see>.
		/// </summary>
		[JsonProperty("topic")]
		[GraphQLField("topic", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string? Topic { get; set; }

		/// <summary>
		/// Gets or sets the update date and time of the webhook subscription.
		/// </summary>
		[JsonProperty("updatedAt")]
		[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
		public DateTime? UpdatedAt { get; set; }

		/// <summary>
		/// Instantiates a new <see cref="WebhookSubscriptionDataGQL"/>.
		/// </summary>
		public WebhookSubscriptionDataGQL()	{}

		/// <summary>
		/// Instantiates a new <see cref="WebhookSubscriptionDataGQL"/>.
		/// </summary>
		/// <param name="topic">The type of event that triggers the webhook.</param>
		/// <param name="format">The <see cref="WebhookSubscriptionFormat"/> of the webhook subscription.</param>
		/// <param name="callback">The URL to which the webhooks events are sent.</param>
		/// <param name="includeFields">An optional array of top-level resource fields that should be serialized and sent in the webhook message.</param>
		public WebhookSubscriptionDataGQL(string topic, string format, string callback, IEnumerable<string> includeFields)
		{
			Topic = topic;
			Format = format;
			Endpoint = new WebhookSubscriptionEndpoint()
			{
				WebhookHttpEndpoint = new WebhookHttpEndpointGQL()
				{
					CallbackUrl = callback,
				}
			};
			IncludeFields = includeFields;
		}
	}
}
