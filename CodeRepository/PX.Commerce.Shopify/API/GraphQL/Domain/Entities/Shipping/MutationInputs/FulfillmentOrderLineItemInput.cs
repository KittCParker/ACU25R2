#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the input fields used to include the quantity of the fulfillment order line item that should be fulfilled.
/// </summary>
public class FulfillmentOrderLineItemInput
{
	/// <summary>
	/// Gets or sets the ID of the fulfillment order line item.
	/// </summary>
	[JsonProperty("id", Required = Required.Always)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the quantity of the fulfillment order line item.
	/// </summary>
	[JsonProperty("quantity", Required = Required.Always)]
	public int Quantity { get; set; }
}
