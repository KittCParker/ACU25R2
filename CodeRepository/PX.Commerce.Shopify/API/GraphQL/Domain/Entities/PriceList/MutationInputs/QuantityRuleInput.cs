#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields to add quanity rule.
	/// </summary>
	public class QuantityRuleInput
	{
		/// <summary>
		/// The quantity increment.
		/// </summary>
		[JsonProperty("increment")]
		public int Increment { get; set; }

		/// <summary>
		/// The quantity minimum.
		/// </summary>
		[JsonProperty("minimum")]
		public int Minimum { get; set; }

		/// <summary>
		/// The quantity minimum.
		/// </summary>
		[JsonProperty("maximum", NullValueHandling = NullValueHandling.Ignore)]
		public int? Maximum { get; set; }

		/// <summary>
		/// The quantity variantId.
		/// </summary>
		[JsonProperty("variantId")]
		public string VariantId { get; set; }
	}
}
