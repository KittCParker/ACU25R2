using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Supported private metafield value types.
	/// </summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public enum PrivateMetafieldValueType
	{
		[EnumMember(Value = "STRING")]
		String = 0,

		[EnumMember(Value = "INTEGER")]
		Integer = 1,

		[EnumMember(Value = "JSON_STRING")]
		JsonString = 2,
	}
}
