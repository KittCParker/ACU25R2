using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The company location fields to use when creating or updating a company location.
/// </summary>
public class CompanyLocationUpdateInput
{
	/// <summary>
	/// The configuration for the buyer's checkout at the company location.
	/// </summary>
	[JsonProperty("buyerExperienceConfiguration")]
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

}
