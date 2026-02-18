#nullable enable
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents The format in which the webhook payload should be sent.
	/// </summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public enum WebhookSubscriptionFormat
	{
		/// <summary>
		/// JSON format.
		/// </summary>
		[EnumMember(Value = "JSON")]
		JSON = 0,

		/// <summary>
		/// XML format.
		/// </summary>
		[EnumMember(Value = "XML")]
		XML = 1,
	}
}
