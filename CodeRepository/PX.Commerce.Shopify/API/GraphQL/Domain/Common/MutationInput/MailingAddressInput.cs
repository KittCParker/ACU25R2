using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The fields used to create or update a mailing address.
	/// </summary>
	public class MailingAddressInput
	{
		/// <summary>
		/// The first line of the address. Typically the street address or PO Box number.
		/// </summary>
		[JsonProperty("address1", NullValueHandling = NullValueHandling.Ignore)]
		public string Address1 { get; set; }

		/// <summary>
		/// The second line of the address. Typically the number of the apartment, suite, or unit.
		/// </summary>
		[JsonProperty("address2", NullValueHandling = NullValueHandling.Ignore)]
		public string Address2 { get; set; }

		/// <summary>
		/// The name of the city, district, village, or town.
		/// </summary>
		[JsonProperty("city", NullValueHandling = NullValueHandling.Ignore)]
		public string City { get; set; }

		/// <summary>
		/// The name of the customer's company or organization.
		/// </summary>
		[JsonProperty("company", NullValueHandling = NullValueHandling.Ignore)]
		public string Company { get; set; }

		/// <summary>
		/// The two-letter code for the country of the address. For example, US.
		/// </summary>
		[JsonProperty("countryCode", NullValueHandling = NullValueHandling.Ignore)]
		public string CountryCode { get; set; }
		
		/// <summary>
		/// The first name of the customer.
		/// </summary>
		[JsonProperty("firstName", NullValueHandling = NullValueHandling.Ignore)]
		public string FirstName { get; set; }

		///<inheritdoc/>
		[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
		public string Id { get; set; }

		/// <summary>
		/// The last name of the customer.
		/// </summary>
		[JsonProperty("lastName", NullValueHandling = NullValueHandling.Ignore)]
		public string LastName { get; set; }

		/// <summary>
		/// A unique phone number for the customer. Formatted using E.164 standard.For example, +16135551111.
		/// </summary>
		[JsonProperty("phone", NullValueHandling = NullValueHandling.Ignore)]
		public string Phone { get; set; }

		/// <summary>
		/// The two-letter code for the region.	For example, ON.
		/// </summary>
		[JsonProperty("provinceCode", NullValueHandling = NullValueHandling.Ignore)]
		public string ProvinceCode { get; set; }

		/// <summary>
		/// The zip or postal code of the address.
		/// </summary>
		[JsonProperty("zip", NullValueHandling = NullValueHandling.Ignore)]
		public string Zip { get; set; }
	}
}
