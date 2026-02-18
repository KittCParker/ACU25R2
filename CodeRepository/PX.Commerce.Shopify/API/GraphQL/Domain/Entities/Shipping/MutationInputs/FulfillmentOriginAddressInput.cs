#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents The input fields used to include the address at which the fulfillment occurred.
/// This input object is intended for tax purposes, as a full address is required for tax providers to accurately calculate taxes.
/// Typically this is the address of the warehouse or fulfillment center.
/// </summary>
public class FulfillmentOriginAddressInput : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the street address of the fulfillment location.
	/// </summary>
	[JsonProperty("address1")]
	public string? Address1 { get; set; }

	/// <summary>
	/// Gets or sets the second line of the address. Typically the number of the apartment, suite, or unit.
	/// </summary>
	[JsonProperty("address2")]
	public string? Address2 { get; set; }

	/// <summary>
	/// Gets or sets the city in which the fulfillment location is located.
	/// </summary>
	[JsonProperty("city")]
	public string? City { get; set; }

	/// <summary>
	/// Gets or sets the country code of the fulfillment location.
	/// </summary>
	[JsonProperty("countryCode", Required = Required.Always)]
	public string? CountryCode { get; set; }

	/// <summary>
	/// Gets or sets the province code of the fulfillment location.
	/// </summary>
	[JsonProperty("provinceCode")]
	public string? ProvinceCode { get; set; }

	/// <summary>
	/// Gets or sets the zip code of the fulfillment location.
	/// </summary>
	[JsonProperty("zip")]
	public string? Zip { get; set; }
}
