#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A discount code applied to an order.
/// </summary>
public abstract class BaseDiscountCodeInput
{
	/// <summary>
	/// The discount code that was entered at checkout.
	/// </summary>
	[JsonProperty("code", Required = Required.Always)]
	public virtual string? Code { get; set; }
}
