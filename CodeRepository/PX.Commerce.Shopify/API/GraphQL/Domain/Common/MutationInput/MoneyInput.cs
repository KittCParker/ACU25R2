using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields for a monetary value with currency.
	/// </summary>
	public class MoneyInput
	{
		/// <summary>
		/// Decimal money amount.
		/// </summary>
		[JsonProperty("amount")]
		public decimal Amount { get; set; }

		/// <summary>
		/// Currency of the money.
		/// </summary>
		[JsonProperty("currencyCode")]
		public string CurrencyCode { get; set; }
	}
}
