#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the input fields used to include the line items of a specified fulfillment order that should be fulfilled.
/// </summary>
public class FulfillmentOrderLineItemsInput
{
	/// <summary>
	/// Gets or sets the ID of the fulfillment order.
	/// </summary>
	[JsonProperty("fulfillmentOrderId", Required = Required.Always)]
	public string? FulfillmentOrderId { get; set; }

	/// <summary>
	/// Gets or sets the fulfillment order line items to be fulfilled. If left blank, all line items of the fulfillment order will be fulfilled.
	/// </summary>
	[JsonProperty("fulfillmentOrderLineItems", Required = Required.Always)]
	public IEnumerable<FulfillmentOrderLineItemInput>? FulfillmentOrderLineItems { get; set; }
}
