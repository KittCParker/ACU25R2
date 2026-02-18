#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields specifying the behavior of checkout for a B2B buyer.
/// </summary>
public class BuyerExperienceConfigurationInput
{
	/// <summary>
	/// Whether to checkout to draft order for merchant review.
	/// </summary>
	[JsonProperty("checkoutToDraft", NullValueHandling = NullValueHandling.Ignore)]
	public bool? CheckoutToDraft { get; set; }

	/// <summary>
	/// Whether to allow customers to edit their shipping address at checkout.
	/// </summary>
	[JsonProperty("editableShippingAddress", NullValueHandling = NullValueHandling.Ignore)]
	public bool? EditableShippingAddress { get; set; }

	/// <summary>
	/// Represents the merchant configured payment terms.
	/// </summary>
	[JsonProperty("paymentTermsTemplateId", NullValueHandling = NullValueHandling.Ignore)]
	public string? PaymentTermsTemplateId { get; set; }
}
