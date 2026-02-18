using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The valid statuses for a draft order.
	/// </summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public enum DraftOrderStatus
	{
		[EnumMember(Value = "OPEN")]
		Open = 0,

		[EnumMember(Value = "COMPLETED")]
		Completed = 1,

		[EnumMember(Value = "INVOICE_SENT")]
		InvoiceSent = 2
	}
}
