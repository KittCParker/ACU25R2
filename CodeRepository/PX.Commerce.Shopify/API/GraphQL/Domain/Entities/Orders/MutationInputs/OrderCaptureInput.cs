#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

	/// <summary>
	/// The input fields for the authorized transaction to capture and the total amount to capture from it.
	/// </summary>
	public class OrderCaptureInput
	{
		/// <summary>
		/// The amount to capture. The capture amount can't be greater than the amount of the authorized transaction.
		/// </summary>
		[JsonProperty("amount")]
		public decimal Amount { get; set; }

		/// <summary>
		/// The currency (in ISO format) that's used to capture the order.
		/// This must be the presentment currency (the currency used by the customer) and is a required field for orders where the currency and presentment currency differ.
		/// </summary>
		[JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore)]
		public string? CurrencyCode { get; set; }

		/// <summary>
		/// Indicates whether this is to be the final capture for the order transaction. Only applies to Shopify Payments authorizations which are multi-capturable.
		/// If true, any uncaptured amount from the authorization will be voided after the capture is completed.
		/// If false, the authorization will remain open for future captures.
		/// </summary>
		[JsonProperty("finalCapture", NullValueHandling = NullValueHandling.Ignore)]
		public bool? FinalCapture { get; set; }

		/// <summary>
		/// The ID of the order to open.
		/// </summary>
		[JsonProperty("id", Required = Required.Always)]
		public string? Id { get; set; }

		/// <summary>
		/// The ID of the authorized transaction to capture.
		/// </summary>
		[JsonProperty("parentTransactionId", Required = Required.Always)]
		public string? ParentTransactionId { get; set; }
	}

