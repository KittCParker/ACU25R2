#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents fulfillment order mutation for Shopify.
/// </summary>
public class FulfillmentOrderMutation
{
	/// <summary>
	/// Gets or sets the payload for the "fulfillmentOrderCancel" mutation.
	/// </summary>
	[JsonProperty("fulfillmentOrderCancel")]
	public FulfillmentOrderCancelPayload? FulfillmentOrderCancelPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "FulfillmentOrderHold" mutation.
	/// </summary>
	[JsonProperty("FulfillmentOrderHold")]
	public FulfillmentOrderHoldPayload? FulfillmentOrderHoldPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "fulfillmentOrderMove" mutation.
	/// </summary>
	[JsonProperty("fulfillmentOrderMove")]
	public FulfillmentOrderMovePayload? FulfillmentOrderMovePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "fulfillmentOrderReleaseHold" mutation.
	/// </summary>
	[JsonProperty("fulfillmentOrderReleaseHold")]
	public FulfillmentOrderReleaseHoldPayload? FulfillmentOrderReleaseHoldPayload { get; set; }
}
