#nullable enable

using System;
using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.BigCommerce.API.REST.Locations;

/// <summary>
/// Response model for https://developer.bigcommerce.com/docs/rest-management/locations#get-locations
/// </summary>
public class Location : BCAPIEntity
{
	/// <summary>
	/// Location immutable unique identifier.
	/// </summary>
	[JsonProperty("id")]
	public int? Id { get; set; }

	/// <summary>
	/// Location user-defined unique identifier.
	/// </summary>
	[JsonProperty("code")]
	public string? Code { get; set; }

	/// <summary>
	/// Location label.
	/// </summary>
	[JsonProperty("label")]
	public string? Label { get; set; }

	/// <summary>
	/// Description of location.
	/// </summary>
	[JsonProperty("description")]
	public string? Description { get; set; }

	/// <summary>
	/// Indicates if the third-party system is the source of truth for inventory values. If set to true, manually editing inventory in BC's control panel will be disabled.
	/// </summary>
	[JsonProperty("managed_by_external_source")]
	public bool? ManagedByExternalSource { get; set; }

	/// <summary>
	/// Describe type of given location. Allowed: PHYSICAL | VIRTUAL
	/// </summary>
	[JsonProperty("type_id")]
	public string? TypeId { get; set; }

	/// <summary>
	/// Indicator of accessibility of the location.
	/// </summary>
	[JsonProperty("enabled")]
	public bool? Enabled { get; set; }

	/// <summary>
	/// Time zone of location.
	/// </summary>
	[JsonProperty("time_zone")]
	public string? TimeZone { get; set; }

	/// <summary>
	/// Time when location was created.
	/// </summary>
	[JsonProperty("created_at")]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// Time of last update of the location.
	/// </summary>
	[JsonProperty("updated_at")]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Indicator of accessibility of location on the storefront.
	/// </summary>
	[JsonProperty("storefront_visibility")]
	public bool? StorefrontVisibility { get; set; }

	/// <summary>
	/// The location's address.
	/// </summary>
	[JsonProperty("address")]
	public LocationAddress? Address { get; set; }

	/// <summary>
	/// Convert external model to local type implementing common location interface.
	/// </summary>
	/// <returns>Converted object.</returns>
	public ILocation ToBCType() =>
		new BCWrapper()
		{
			Id = Id.ToString(),
			Active = Enabled,
			Name = Label,
		};

	/// <summary>
	/// Slim container for location info
	/// </summary>
	public class BCWrapper : ILocation
	{
		public string? Id { get; set; }
		public string? Name { get; set; }
		public bool? Active { get; set; }
	}
}
