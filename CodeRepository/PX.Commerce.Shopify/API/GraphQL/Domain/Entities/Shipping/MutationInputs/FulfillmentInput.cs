#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the input fields used to create a fulfillment from fulfillment orders.
/// </summary>
public class FulfillmentInput
{
	/// <summary>
	/// Gets or sets pairs of fulfillment_order_id and fulfillment_order_line_items that represent the fulfillment order line items that have to be fulfilled for each fulfillment order.
	/// For any given pair, if the fulfillment order line items are left blank then all the fulfillment order line items of the associated fulfillment order ID will be fulfilled.
	/// </summary>
	[JsonProperty("lineItemsByFulfillmentOrder", Required = Required.Always)]
	public IEnumerable<FulfillmentOrderLineItemsInput>? LineItemsByFulfillmentOrder { get; set; }

	/// <summary>
	/// Gets or sets whether the customer is notified. If true, then a notification is sent when the fulfillment is created. The default value is false.
	/// </summary>
	[JsonProperty("notifyCustomer")]
	public bool NotifyCustomer { get; set; }

	/// <summary>
	/// Gets or sets the address information about the location from which the order was fulfilled.
	/// </summary>
	[JsonProperty("originAddress")]
	public FulfillmentOriginAddressInput? OriginAddress { get; set; }

	/// <summary>
	/// Gets or sets the fulfillment's tracking information, including a tracking URL, a tracking number, and the company associated with the fulfillment.
	/// </summary>
	[JsonProperty("trackingInfo")]
	public FulfillmentTrackingInput? TrackingInfo { get; set; }
}
