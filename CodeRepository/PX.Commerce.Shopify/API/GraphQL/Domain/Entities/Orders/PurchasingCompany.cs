using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents information about the purchasing company for the order or draft order.
/// </summary>
public class PurchasingCompany
{
	/// <summary>
	/// The company associated to the order or draft order.
	/// </summary>
	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(CompanyDataGQL))]
	public CompanyDataGQL Company { get; set; }

	/// <summary>
	/// The company contact associated to the order or draft order.
	/// </summary>
	[JsonProperty("contact")]
	[GraphQLField("contact", GraphQLConstants.DataType.Object, typeof(CompanyContactDataGQL))]
	public CompanyContactDataGQL CompanyContact { get; set; }

	/// <summary>
	/// The company location associated to the order or draft order.
	/// </summary>
	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(CompanyLocationDataGQL))]
	public CompanyLocationDataGQL CompanyLocation { get; set; }
}
