using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields to set a price list adjustment.
	/// </summary>
	public class PriceListAdjustmentInput
	{
		/// <summary>
		/// The type of price adjustment, such as percentage increase or decrease.
		/// </summary>
		[JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
		public string Type { get; set; }

		/// <summary>
		/// The value of the price adjustment as specified by the type.
		/// </summary>
		[JsonProperty("value")]
		public decimal Value { get; set; }

	}
}
