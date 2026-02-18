#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST.Locations;

/// <summary>
/// Object with latitude and longitude that points at the location.
/// </summary>
public class GeoCoordinates : BCAPIEntity
{
	/// <summary>
	/// The latitude.
	/// </summary>
	[JsonProperty("latitude")]
	public double? Latitude { get; set; }

	/// <summary>
	/// The longitude.
	/// </summary>
	[JsonProperty("longitude")]
	public double? Longitude { get; set; }
}
