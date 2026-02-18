#nullable enable

using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields used to create a payment schedule for payment terms.
/// </summary>
public class PaymentScheduleInput
{
	/// <summary>
	/// Specifies the date and time when the payment schedule is due. This field must be provided for fixed type payment terms.
	/// </summary>
	[JsonProperty("dueAt", NullValueHandling = NullValueHandling.Ignore)]
	public DateTime? DueAt { get; set; }

	/// <summary>
	/// Specifies the date and time that the payment schedule was issued. This field must be provided for net type payment terms.
	/// </summary>
	[JsonProperty("issuedAt", NullValueHandling = NullValueHandling.Ignore)]
	public DateTime? IssuedAt { get; set; }
}
