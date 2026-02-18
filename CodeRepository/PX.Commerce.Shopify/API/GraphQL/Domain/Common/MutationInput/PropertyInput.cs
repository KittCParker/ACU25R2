#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Often used to provide product customization options.
	/// </summary>
	public class PropertyInput
	{
		/// <summary>
		/// Key or name of the Property.
		/// </summary>
		[JsonProperty("name", Required = Required.Always)]
		public string? Name { get; set; }

		/// <summary>
		/// Value of the Property.
		/// </summary>
		[JsonProperty("value", Required = Required.Always)]
		public string? Value { get; set; }
	}
}
