#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the settings describing the behavior of checkout for a B2B buyer.
/// </summary>
public class BuyerExperienceConfigurationGQL : BCAPIEntity
{
	/// <summary>
	/// Whether to checkout to draft order for merchant review.
	/// </summary>
	[JsonProperty("checkoutToDraft")]
	[GraphQLField("checkoutToDraft", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? CheckoutToDraft { get; set; }

	/// <summary>
	/// Whether to allow customers to use editable shipping addresses.
	/// </summary>
	[JsonProperty("editableShippingAddress")]
	[GraphQLField("editableShippingAddress", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? EditableShippingAddress { get; set; }

	/// <summary>
	/// Represents the merchant configured payment terms.
	/// </summary>
	[JsonProperty("paymentTermsTemplate")]
	[GraphQLField("paymentTermsTemplate", GraphQLConstants.DataType.Object, typeof(PaymentTermsTemplateGQL))]
	public PaymentTermsTemplateGQL? PaymentTermsTemplate { get; set; }
}
