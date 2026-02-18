using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields required to create a publication.
	/// </summary>
	public class PublicationCreateInput
	{
		/// <summary>
		/// Whether to automatically add newly created products to this publication.
		/// </summary>
		[JsonProperty("autoPublish")]
		public bool AutoPublish { get; set; }
		/// <summary>
		/// The ID of the catalog.
		/// </summary>
		[JsonProperty("catalogId", NullValueHandling = NullValueHandling.Ignore)]
		public string CatalogId { get; set; }

		/// <summary>
		/// Whether to create an empty publication or prepopulate it with all products.
		/// EMPTY
		/// ALL_PRODUCTS
		/// </summary>
		[JsonProperty("defaultState")]
		public string DefaultState { get; set; } = "EMPTY";

	}
}
