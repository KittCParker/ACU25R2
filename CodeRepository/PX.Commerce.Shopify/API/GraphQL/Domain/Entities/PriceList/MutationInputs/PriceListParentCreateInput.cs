using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields to create a price list adjustment.
	/// </summary>
	public class PriceListParentCreateInput
	{
		public PriceListParentCreateInput()
		{
			Adjustment = new PriceListAdjustmentInput { Type = PriceListAdjustmentTypeGQL.PercentageDecrease, Value = 0 };
			Settings = new PriceListAdjustmentSettingsInput { CompareAtMode = PriceListCompareAtModeGQL.Nullify };
		}
		/// <summary>
		/// The relative adjustments to other prices.
		/// </summary>
		[JsonProperty("adjustment")]
		public PriceListAdjustmentInput Adjustment { get; set; }

		/// <summary>
		/// The input fields to set a price list's adjustment settings.
		/// </summary>
		[JsonProperty("settings")]
		public PriceListAdjustmentSettingsInput Settings { get; set; }

	}
}
