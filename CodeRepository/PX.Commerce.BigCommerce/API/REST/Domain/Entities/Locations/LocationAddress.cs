#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST.Locations;

/// <summary>
/// Address for the location model from https://api.bigcommerce.com/stores/{store_hash}/v3/inventory/locations
/// </summary>
public class LocationAddress : BCAPIEntity
{
	/// <summary>
	/// Main address information.
	/// </summary>
	[JsonProperty("address1")]
	public string? Address1 { get; set; }

	/// <summary>
	/// Additional address information.
	/// </summary>
	[JsonProperty("address2")]
	public string? Address2 { get; set; }

	/// <summary>
	/// The city where the location is located.
	/// </summary>
	[JsonProperty("city")]
	public string? City { get; set; }

	/// <summary>
	/// The state where the location is located.
	/// </summary>
	[JsonProperty("state")]
	public string? State { get; set; }

	/// <summary>
	/// Zip code of the location.
	/// </summary>
	[JsonProperty("zip")]
	public string? PostalCode { get; set; }

	/// <summary>
	/// Email of the location.
	/// </summary>
	[JsonProperty("email")]
	public string? Email { get; set; }

	/// <summary>
	/// Phone number of the location.
	/// </summary>
	[JsonProperty("phone")]
	public string? Phone { get; set; }

	/// <summary>
	/// ISO 3166-1 alpha-3 code.
	/// </summary>
	[JsonProperty("country_code")]
	public string? CountryCode { get; set; }

	/// <summary>
	/// Object with latitude and longitude that points at the location.
	/// </summary>
	[JsonProperty("geo_coordinates")]
	public GeoCoordinates? GeoCoordinates { get; set; }
}
