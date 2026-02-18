#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the input fields for the fulfillment hold applied on the fulfillment order.
/// </summary>
public class FulfillmentOrderHoldInput
{
	/// <summary>
	/// Gets or sets the reason for the fulfillment hold.
	/// </summary>
	[JsonProperty("reason", Required = Required.Always)]
	public string? Reason { get; set; }
}
