
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Contains mutation for draftOrder, order
/// </summary>
public class OrderMutation
{
	/// <summary>
	/// The payload for the DraftOrderCreate mutation.
	/// </summary>
	[JsonProperty("draftOrderCreate")]
	public DraftOrderCreatePayload DraftOrderCreate { get; set; }

	/// <summary>
	/// The payload for the DraftOrderUpdate mutation.
	/// </summary>
	[JsonProperty("draftOrderUpdate")]
	public DraftOrderUpdatePayload DraftOrderUpdate { get; set; }

	/// <summary>
	/// The payload for the draftOrderDelete mutation.
	/// </summary>
	[JsonProperty("draftOrderDelete")]
	public DraftOrderDeletePayload DraftOrderDelete { get; set; }

	/// <summary>
	/// The payload for the draftOrderComplete mutation.
	/// </summary>
	[JsonProperty("draftOrderComplete")]
	public DraftOrderCompletePayload DraftOrderComplete { get; set; }

	/// <summary>
	/// The payload for the OrderClose mutation.
	/// </summary>
	[JsonProperty("orderClose")]
	public OrderClosePayload OrderClose { get; set; }

	/// <summary>
	/// The payload for the orderCancel mutation.
	/// </summary>
	[JsonProperty("orderCancel")]
	public OrderCancelPayload OrderCancel { get; set; }

	/// <summary>
	/// The payload for the orderOpen mutation.
	/// </summary>
	[JsonProperty("orderOpen")]
	public OrderOpenPayload OrderOpen { get; set; }

	/// <summary>
	/// The payload for the orderUpdate mutation.
	/// </summary>
	[JsonProperty("orderUpdate")]
	public OrderUpdatePayload OrderUpdate { get; set; }

	/// <summary>
	/// The payload for the orderCreate mutation.
	/// </summary>
	[JsonProperty("orderCreate")]
	public OrderCreatePayload OrderCreate { get; set; }
}
