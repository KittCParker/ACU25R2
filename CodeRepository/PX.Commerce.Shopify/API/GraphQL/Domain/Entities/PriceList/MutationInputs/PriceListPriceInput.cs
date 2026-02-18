using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields for providing the fields and values to use when creating or updating a fixed price list price.
	/// </summary>
	public class PriceListPriceInput
	{
		/// <summary>
		/// The compare-at price of the product variant on this price list.
		/// </summary>
		[JsonProperty("compareAtPrice", NullValueHandling = NullValueHandling.Ignore)]
		public MoneyInput CompareAtPrice { get; set; }

		/// <summary>
		/// The price of the product variant on this price list.
		/// </summary>
		[JsonProperty("price")]
		public MoneyInput Price { get; set; }

		/// <summary>
		/// The product variant ID associated with the price list price.
		/// </summary>
		[JsonProperty("variantId")]
		public string VariantId { get; set; }

	}
}
