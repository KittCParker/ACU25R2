# nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a list of paymentTermsTemplate response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PaymentTermsTemplateGQLResponse : IEntityResponse<List<PaymentTermsTemplateGQL>>
{
	/// <inheritdoc/>
	[JsonProperty("paymentTermsTemplates")]
	public List<PaymentTermsTemplateGQL>? TEntityData { get; set; }
}
