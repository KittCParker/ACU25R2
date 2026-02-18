using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields to set a price list's adjustment settings.
	/// </summary>
	public class PriceListAdjustmentSettingsInput
	{
		/// <summary>
		/// Determines how adjustments are applied to compare at prices.
		/// </summary>
		[JsonProperty("compareAtMode")]
		public string CompareAtMode { get; set; }

	}
}
