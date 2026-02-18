#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Service options for the mutation.
/// </summary>
public class OrderCreateOptionsInput
{
	/// <summary>
	/// The behaviour to use when updating inventory.
	/// </summary>
	[JsonProperty("inventoryBehaviour")]
	public string InventoryBehaviour { get; set; } = OrderCreateInputsInventoryBehavior.Bypass;

	/// <summary>
	/// Whether to send a shipping confirmation to the customer.
	/// </summary>
	[JsonProperty("sendFulfillmentReceipt")]
	public bool SendFulfillmentReceipt { get; set; } = false;

	/// <summary>
	/// Whether to send an order confirmation to the customer.
	/// </summary>
	[JsonProperty("sendReceipt", NullValueHandling = NullValueHandling.Ignore)]
	public bool SendReceipt { get; set; } = false;
}

