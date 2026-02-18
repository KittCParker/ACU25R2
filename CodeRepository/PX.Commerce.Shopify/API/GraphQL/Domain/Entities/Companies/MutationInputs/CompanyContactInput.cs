using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The company contact attributes to use when creating a company or updating a company contact.
	/// </summary>
	public class CompanyContactInput
	{
		/// <summary>
		/// The unique email address of the company contact.
		/// </summary>
		[JsonProperty("email")]
		public string Email { get; set; }

		/// <summary>
		/// The company contact's first name.
		/// </summary>
		[JsonProperty("firstName")]
		public string FirstName { get; set; }

		/// <summary>
		/// The company contact's last name.
		/// </summary>
		[JsonProperty("lastName")]
		public string LastName { get; set; }

		/// <summary>
		/// The phone number of the company contact.
		/// </summary>
		[JsonProperty("phone", NullValueHandling = NullValueHandling.Ignore)]
		public string Phone { get; set; }

		/// <summary>
		/// The title of the company contact.
		/// </summary>
		[JsonProperty("title")]
		public string Title { get; set; }
	}
}
