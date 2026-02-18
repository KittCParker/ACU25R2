using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields required to update a catalog.
	/// </summary>
	public class CatalogUpdateInput
	{
		/// <summary>
		/// The context associated with the catalog.
		/// </summary>
		[JsonProperty("context", NullValueHandling = NullValueHandling.Ignore)]
		public CatalogContextInput Context { get; set; }

		/// <summary>
		/// The ID of the price list to associate to the catalog.
		/// </summary>
		[JsonProperty("priceListId", NullValueHandling = NullValueHandling.Ignore)]
		public string PriceListId { get; set; }

		/// <summary>
		/// The ID of the publication to associate to the catalog.
		/// </summary>
		[JsonProperty("publicationId", NullValueHandling = NullValueHandling.Ignore)]
		public string PublicationId { get; set; }

		/// <summary>
		/// The status of the catalog.
		/// </summary>
		[JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
		public string Status { get; set; }

		/// <summary>
		/// The name of the catalog.
		/// </summary>
		[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
		public string Title { get; set; }

	}
}
