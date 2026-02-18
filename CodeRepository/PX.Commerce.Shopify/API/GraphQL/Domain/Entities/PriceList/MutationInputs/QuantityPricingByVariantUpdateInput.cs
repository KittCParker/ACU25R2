#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Input to update quantity pricing by variant
	/// </summary>
	public class QuantityPricingByVariantUpdateInput
	{
		public QuantityPricingByVariantUpdateInput()
		{
			QuantityRulesToAdd = new();
			PricesToAdd = new();
			QuantityPriceBreaksToAdd = new();
			PricesToDeleteByVariantId = new();
			QuantityRulesToDeleteByVariantId = new();
			QuantityPriceBreaksToDelete = new();
		}

		/// <summary>
		/// A list of fixed prices to add.
		/// </summary>
		[JsonProperty("pricesToAdd", NullValueHandling = NullValueHandling.Ignore)]
		public List<PriceListPriceInput> PricesToAdd { get; set; }

		/// <summary>
		/// A list of variant IDs that identify which fixed prices to remove.
		/// </summary>
		[JsonProperty("pricesToDeleteByVariantId", NullValueHandling = NullValueHandling.Ignore)]
		public List<string> PricesToDeleteByVariantId { get; set; }

		/// <summary>
		/// A list of quantity price breaks to add.
		/// </summary>
		[JsonProperty("quantityPriceBreaksToAdd", NullValueHandling = NullValueHandling.Ignore)]
		public List<QuantityPriceBreakInput> QuantityPriceBreaksToAdd { get; set; }

		/// <summary>
		/// A list of quantity rules to add.
		/// </summary>
		[JsonProperty("quantityRulesToAdd", NullValueHandling = NullValueHandling.Ignore)]
		public List<QuantityRuleInput> QuantityRulesToAdd { get; set; }

		/// <summary>
		/// A list of quantity price break IDs that identify which quantity breaks to remove.
		/// </summary>
		[JsonProperty("quantityPriceBreaksToDelete", NullValueHandling = NullValueHandling.Ignore)]
		public List<string> QuantityPriceBreaksToDelete { get; set; }

		/// <summary>
		/// A list of variant IDs that identify which quantity rules to remove.
		/// </summary>
		[JsonProperty("quantityRulesToDeleteByVariantId", NullValueHandling = NullValueHandling.Ignore)]
		public List<string> QuantityRulesToDeleteByVariantId { get; set; }


	}
}
