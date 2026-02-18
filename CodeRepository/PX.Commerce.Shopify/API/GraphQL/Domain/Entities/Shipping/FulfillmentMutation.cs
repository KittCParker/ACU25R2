#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents fulfillment mutation for Shopify.
/// </summary>
public class FulfillmentMutation
{
	/// <summary>
	/// Gets or sets the payload for the "fulfillmentCancel" mutation.
	/// </summary>
	[JsonProperty("fulfillmentCancel")]
	public FulfillmentCancelPayload? FulfillmentCancelPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "fulfillmentCreate" mutation.
	/// </summary>
	[JsonProperty("fulfillmentCreate")]
	public FulfillmentCreatePayload? FulfillmentCreatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "fulfillmentTrackingInfoUpdate" mutation.
	/// </summary>
	[JsonProperty("fulfillmentTrackingInfoUpdate")]
	public FulfillmentTrackingInfoUpdatePayload? FulfillmentTrackingInfoUpdatePayload { get; set; }
}
