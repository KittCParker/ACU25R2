using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields to create a price list.
	/// </summary>
	public class PriceListCreateInput
	{
		public PriceListCreateInput()
		{
			Parent = new PriceListParentCreateInput();
		}
		/// <summary>
		/// The ID of the catalog to associate with this price list.If the catalog was already associated with another price list then it will be unlinked.
		/// </summary>
		[JsonProperty("catalogId", NullValueHandling = NullValueHandling.Ignore)]
		public string CatalogId { get; set; }

		/// <summary>
		/// Three letter currency code for fixed prices associated with this price list.
		/// </summary>
		[JsonProperty("currency")]
		public string Currency { get; set; }

		/// <summary>
		/// Relative adjustments to other prices.
		/// </summary>
		[JsonProperty("parent")]
		public PriceListParentCreateInput Parent { get; set; }

		/// <summary>
		/// The unique name of the price list, used as a human-readable identifier.
		/// </summary>
		[JsonProperty("name")]
		public string Name { get; set; }

	}
}
