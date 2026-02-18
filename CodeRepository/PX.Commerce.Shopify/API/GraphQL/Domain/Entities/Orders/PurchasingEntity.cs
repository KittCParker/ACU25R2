using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents information about the purchasing entity for the order or draft order.
/// This is the union object in Shopify, it may be a CustomerData object, maybe a PurchasingCompany object
/// </summary>
public class PurchasingEntity
{
	#region CustomerData
	
	[JsonProperty("email")]
	[GraphQLField("email", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string Email { get; set; }

	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string Id { get; set; }

	[JsonProperty("firstName")]
	[GraphQLField("firstName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string FirstName { get; set; }

	[JsonProperty("lastName")]
	[GraphQLField("lastName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string LastName { get; set; }

	[JsonProperty("legacyResourceId")]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string LegacyResourceId { get; set; }

	[JsonProperty("phone")]
	[GraphQLField("phone", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, "Customer")]
	public string Phone { get; set; }

	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime, "Customer")]
	public DateTime? UpdatedAt { get; set; }

	#endregion

	#region PurchasingCompanyData

	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(CompanyDataGQL), AbstractObjectType = nameof(PurchasingCompany))]
	public CompanyDataGQL Company { get; set; }

	[JsonProperty("contact")]
	[GraphQLField("contact", GraphQLConstants.DataType.Object, typeof(CompanyContactDataGQL), AbstractObjectType = nameof(PurchasingCompany))]
	public CompanyContactDataGQL CompanyContact { get; set; }

	[JsonProperty("location")]
	[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(CompanyLocationDataGQL), AbstractObjectType = nameof(PurchasingCompany))]
	public CompanyLocationDataGQL CompanyLocation { get; set; }
	#endregion
}
