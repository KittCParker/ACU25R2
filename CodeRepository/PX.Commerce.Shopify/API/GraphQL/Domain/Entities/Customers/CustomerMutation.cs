
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Contains queries for mutations
/// </summary>
public class CustomerMutation
{
	/// <summary>
	/// The payload for the customerCreate mutation.
	/// </summary>
	[JsonProperty("customerCreate")]
	public CustomerCreatePayload CustomerCreate { get; set; }

	/// <summary>
	/// The payload for the CustomerUpdate mutation.
	/// </summary>
	[JsonProperty("customerUpdate")]
	public CustomerUpdatePayload CustomerUpdate { get; set; }

	/// <summary>
	/// The payload for the customerDelete mutation.
	/// </summary>
	[JsonProperty("customerDelete")]
	public CustomerDeletePayload CustomerDelete { get; set; }

	/// <summary>
	/// The payload for the customerUpdateDefaultAddress mutation.
	/// </summary>
	[JsonProperty("customerUpdateDefaultAddress")]
	public CustomerUpdateDefaultAddressPayload CustomerUpdateDefaultAddress { get; set; }
}
