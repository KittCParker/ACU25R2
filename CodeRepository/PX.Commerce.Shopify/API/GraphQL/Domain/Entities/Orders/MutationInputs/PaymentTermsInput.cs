#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields to create payment terms. Payment terms set the date that payment is due.
/// </summary>
public class PaymentTermsInput
{
	/// <summary>
	/// Specifies the payment schedules for the payment terms.
	/// </summary>
	[JsonProperty("paymentSchedules", NullValueHandling = NullValueHandling.Ignore)]
	public List<PaymentScheduleInput>? PaymentSchedules { get; set; }

	/// <summary>
	/// Specifies the ID of the payment terms template. Payment terms templates provide preset configurations to create common payment terms.
	/// </summary>
	[JsonProperty("paymentTermsTemplateId", NullValueHandling = NullValueHandling.Ignore)]
	public string? PaymentTermsTemplateId { get; set; }
}
