#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields for a fulfillment to create for an order.
/// </summary>
public class OrderCreateFulfillmentInput
{
	/// <summary>
	/// The ID of the location to fulfill the order from.
	/// </summary>
	[JsonProperty("locationId", Required = Required.Always)]
	public string? LocationId { get; set; }

	/// <summary>
	/// Whether the customer should be notified of changes with the fulfillment.
	/// Default is false.
	/// </summary>
	[JsonProperty("notifyCustomer", NullValueHandling = NullValueHandling.Ignore)]
	public bool? NotifyCustomer { get; set; } = false;

	/// <summary>
	/// The address at which the fulfillment occurred.
	/// </summary>
	[JsonProperty("originAddress", NullValueHandling = NullValueHandling.Ignore)]
	public FulfillmentOriginAddressInput? OriginAddress { get; set; }

	/// <summary>
	/// The status of the shipment.
	/// </summary>
	[JsonProperty("shipmentStatus", NullValueHandling = NullValueHandling.Ignore)]
	public string? ShipmentStatus { get; set; }

	/// <summary>
	/// The name of the tracking company.
	/// </summary>
	[JsonProperty("trackingCompany", NullValueHandling = NullValueHandling.Ignore)]
	public string? TrackingCompany { get; set; }

	/// <summary>
	/// The tracking number of the fulfillment.
	/// </summary>
	[JsonProperty("trackingNumber", NullValueHandling = NullValueHandling.Ignore)]
	public string? TrackingNumber { get; set; }
}
