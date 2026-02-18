using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Specifies the input fields required for an attribute.
	/// </summary>
	public class AttributeInput
	{
		/// <summary>
		/// Key or name of the attribute.
		/// </summary>
		[JsonProperty("key")]
		public string Key { get; set; }

		/// <summary>
		/// Value of the attribute.
		/// </summary>
		[JsonProperty("value")]
		public string Value { get; set; }
	}
}
