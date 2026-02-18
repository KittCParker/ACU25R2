using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides the fields and values to use when creating a company and its associated resources.
	/// </summary>
	public class CompanyCreateInput
	{
		/// <summary>
		/// The attributes for the company.
		/// </summary>
		[JsonProperty("company", NullValueHandling = NullValueHandling.Ignore)]
		public CompanyInput Company { get; set; }

		/// <summary>
		/// The attributes for the company contact.
		/// </summary>
		[JsonProperty("companyContact", NullValueHandling = NullValueHandling.Ignore)]
		public CompanyContactInput CompanyContact { get; set; }

		/// <summary>
		/// The attributes for the company location.
		/// </summary>
		[JsonProperty("companyLocation", NullValueHandling = NullValueHandling.Ignore)]
		public CompanyLocationInput CompanyLocation { get; set; }
	}
}
