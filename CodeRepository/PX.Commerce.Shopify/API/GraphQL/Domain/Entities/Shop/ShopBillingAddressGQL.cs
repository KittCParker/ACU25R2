#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Reflection;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an address for a shop.
/// </summary>
public class ShopBillingAddressGQL : BaseAddress, INode
{
	/// <summary>
	/// Get or sets the name of the country.
	/// </summary>
	[PIIData]
	[JsonProperty("country")]
	[GraphQLField("country", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Country { get; set; }

	/// <summary>
	/// Get or sets the two-letter code for the country of the address. For example, US.
	/// </summary>
	[PIIData]
	[JsonProperty("countryCodeV2")]
	[GraphQLField("countryCodeV2", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CountryCode { get; set; }

	///<inheritdoc/>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Get or sets the latitude coordinate of the customer address.
	/// </summary>
	[PIIData]
	[JsonProperty("latitude")]
	[GraphQLField("latitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
	public decimal? Latitude { get; set; }

	/// <summary>
	/// Get or sets the longitude coordinate of the customer address.
	/// </summary>
	[PIIData]
	[JsonProperty("longitude")]
	[GraphQLField("longitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
	public decimal? Longitude { get; set; }

	/// <summary>
	/// Get or sets the region of the address, such as the province, state, or district.
	/// </summary>
	[PIIData]
	[JsonProperty("province")]
	[GraphQLField("province", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Province { get; set; }

	/// <summary>
	/// Get or sets the two-letter code for the region.	For example, ON.
	/// </summary>
	[PIIData]
	[JsonProperty("provinceCode")]
	[GraphQLField("provinceCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? ProvinceCode { get; set; }
}
