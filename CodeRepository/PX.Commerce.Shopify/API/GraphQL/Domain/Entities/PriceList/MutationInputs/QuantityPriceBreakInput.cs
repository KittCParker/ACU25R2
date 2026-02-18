#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Input fields for quantity price break
	/// </summary>
	public  class QuantityPriceBreakInput
	{
		/// <summary>
		/// The minimum required quantity for a variant to qualify for this price.
		/// </summary>
		[JsonProperty("minimumQuantity")]
		public int MinimumQuantity { get; set; }

		/// <summary>
		/// The price of the product variant when its quantity meets the break's minimum quantity.
		/// </summary>
		[JsonProperty("price")]
		public Money Price { get; set; }

		/// <summary>
		/// The product variant ID associated with the quantity break.
		/// </summary>
		[JsonProperty("variantId")]
		public string VariantId { get; set; }
	}
}
