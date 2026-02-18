using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields for applying an order-level discount to a draft order.
	/// </summary>
	public class DraftOrderAppliedDiscountInput
	{
		/// <summary>
		/// The applied amount of the discount in the specified currency.
		/// </summary>
		[JsonProperty("amountWithCurrency", NullValueHandling = NullValueHandling.Ignore)]
		public MoneyInput AmountWithCurrency { get; set; }

		/// <summary>
		/// Reason for the discount.
		/// </summary>
		[JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
		public string Description { get; set; }

		/// <summary>
		/// Title of the discount.
		/// </summary>
		[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
		public string Title { get; set; }

		/// <summary>
		/// The value of the discount. If the type of the discount is fixed amount, then this is a fixed dollar amount. If the type is percentage, then this is the percentage.
		/// </summary>
		[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
		public decimal? Value { get; set; }

		/// <summary>
		/// The type of discount.
		/// </summary>
		[JsonProperty("valueType", NullValueHandling = NullValueHandling.Ignore)]
		public DraftOrderAppliedDiscountType ValueType { get; set; }
	}
}
