using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The input fields for the context in which the catalog's publishing and pricing rules apply.
	/// </summary>
	public class CatalogContextInput
	{
		/// <summary>
		/// The IDs of the company locations to associate to the catalog.
		/// </summary>
		[JsonProperty("companyLocationIds")]
		public List<string> CompanyLocationIds { get; set; }

	}
}
