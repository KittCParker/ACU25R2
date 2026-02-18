using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The company location fields to use when creating or updating a company location.
/// </summary>
public class CompanyLocationInput
{
	/// <summary>
	/// The input fields to create or update the billing address for a company location.
	/// </summary>
	[JsonProperty("billingAddress", NullValueHandling = NullValueHandling.Ignore)]
	public CompanyAddressInput BillingAddress { get; set; }

	/// <summary>
	/// Whether the billing address is the same as the shipping address.
	/// If the value is true, then the input for billingAddress is ignored.
	/// </summary>
	[JsonProperty("billingSameAsShipping", NullValueHandling = NullValueHandling.Ignore)]
	public bool BillingSameAsShipping { get; set; }

	/// <summary>
	/// The configuration for the buyer's checkout at the company location.
	/// </summary>
	[JsonProperty("buyerExperienceConfiguration", NullValueHandling = NullValueHandling.Ignore)]
	public BuyerExperienceConfigurationInput BuyerExperienceConfiguration { get; set; }

	/// <summary>
	/// A unique externally-supplied identifier for the company location.
	/// </summary>
	[JsonProperty("externalId")]
	public string ExternalID { get; set; }

	/// <summary>
	/// The name of the company location.
	/// </summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>
	/// The note of the company location.
	/// </summary>
	[JsonProperty("note")]
	public string Note { get; set; }

	/// <summary>
	/// The phone number of the company location.
	/// </summary>
	[JsonProperty("phone", NullValueHandling = NullValueHandling.Ignore)]
	public string Phone { get; set; }

	/// <summary>
	/// The input fields to create or update the shipping address for a company location.
	/// </summary>
	[JsonProperty("shippingAddress", NullValueHandling = NullValueHandling.Ignore)]
	public CompanyAddressInput ShippingAddress { get; set; }

	/// <summary>
	/// The tax registration ID of the company location.
	/// </summary>
	[JsonProperty("taxRegistrationId", NullValueHandling = NullValueHandling.Ignore)]
	public string TaxRegistrationId { get; set; }

}
