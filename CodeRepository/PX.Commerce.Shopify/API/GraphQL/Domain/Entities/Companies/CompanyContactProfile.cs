#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a person that acts on behalf of company associated to a customer.
/// </summary>
[GraphQLObject(NodeName = "companyContactProfiles")]
public class CompanyContactProfile : INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// The company to which the contact belongs.
	/// </summary>
	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(LightCompany))]
	public LightCompany? Company { get; set; }
}
