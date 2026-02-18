using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Specifies the company to delete by its ID.
	/// </summary>
	public class CompanyDeleteInput
	{
		/// <summary>
		/// The ID of the company to delete.
		/// </summary>
		[JsonProperty("id")]
		public string Id { get; set; }
	}
}
