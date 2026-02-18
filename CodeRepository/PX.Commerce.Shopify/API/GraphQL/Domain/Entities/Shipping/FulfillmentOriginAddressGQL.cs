#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the address at which the fulfillment occurred.
/// This object is intended for tax purposes, as a full address is required for tax providers to accurately calculate taxes.
/// Typically this is the address of the warehouse or fulfillment center.
/// </summary>
public class FulfillmentOriginAddressGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the street address of the fulfillment location.
	/// </summary>
	[JsonProperty("address1")]
	[GraphQLField("address1", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Address1 { get; set; }

	/// <summary>
	/// Gets or sets the second line of the address. Typically the number of the apartment, suite, or unit.
	/// </summary>
	[JsonProperty("address2")]
	[GraphQLField("address2", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Address2 { get; set; }

	/// <summary>
	/// Gets or sets the city in which the fulfillment location is located.
	/// </summary>
	[JsonProperty("city")]
	[GraphQLField("city", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? City { get; set; }

	/// <summary>
	/// Gets or sets the country code of the fulfillment location.
	/// </summary>
	[JsonProperty("countryCode")]
	[GraphQLField("countryCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CountryCode { get; set; }

	/// <summary>
	/// Gets or sets the province code of the fulfillment location.
	/// </summary>
	[JsonProperty("provinceCode")]
	[GraphQLField("provinceCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? ProvinceCode { get; set; }

	/// <summary>
	/// Gets or sets the zip code of the fulfillment location.
	/// </summary>
	[JsonProperty("zip")]
	[GraphQLField("zip", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Zip { get; set; }
}
