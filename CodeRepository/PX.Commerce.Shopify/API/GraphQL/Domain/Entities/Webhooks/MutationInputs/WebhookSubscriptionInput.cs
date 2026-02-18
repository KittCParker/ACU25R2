#nullable enable
using Newtonsoft.Json;
using PX.Objects.Common;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the input for creating a webhook subscription.
	/// </summary>
	public class WebhookSubscriptionInput
	{
		/// <summary>
		/// Gets or sets the URL where the webhook should send the POST request when the event occurs.
		/// </summary>
		[JsonProperty("callbackUrl", NullValueHandling = NullValueHandling.Ignore)]
		[Obsolete(Messages.ItemIsObsoleteAndWillBeRemoved2026R2)]
		public string? CallbackUrl { get; set; }

		/// <summary>
		/// Gets or sets a filter to apply to the webhook payload.
		/// </summary>
		[JsonProperty("filter")]
		public string? Filter { get; set; }

		/// <summary>
		/// Gets or sets the format in which the webhook payload should be sent. Can be JSON or XML.
		/// </summary>
		[JsonProperty("format")]
		public string? Format { get; set; }

		/// <summary>
		/// Gets or sets a list of fields to include in the webhook payload.
		/// </summary>
		[JsonProperty("includeFields")]
		public IEnumerable<string>? IncludeFields { get; set; }

		/// <summary>
		/// Gets or sets a list of metafield namespaces to include in the webhook payload.
		/// </summary>
		[JsonProperty("metafieldNamespaces")]
		public IEnumerable<string>? MetafieldNamespaces { get; set; }

		/// <summary>
		/// Gets or sets the URI where the webhook should send the POST request when the event occurs.
		/// </summary>
		[JsonProperty("uri")]
		public string? Uri { get; set; }
	}
}
