using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The company attributes to use when creating or updating a company.
	/// </summary>
	public class CompanyInput
	{
		/// <summary>
		/// A unique externally-supplied identifier for the company.
		/// </summary>
		[JsonProperty("externalId")]
		public string ExternalId { get; set; }

		/// <summary>
		/// The name of the company.
		/// </summary>
		[JsonProperty("name")]
		public string Name { get; set; }

		/// <summary>
		/// A note about the company.
		/// </summary>
		[JsonProperty("note")]
		public string Note { get; set; }
	}
}
