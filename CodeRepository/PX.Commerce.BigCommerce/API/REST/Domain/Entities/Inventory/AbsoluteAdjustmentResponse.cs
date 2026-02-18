#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.BigCommerce.API.REST.Inventory;

/// <summary>
/// Response model for https://developer.bigcommerce.com/docs/rest-management/inventory/adjustments#absolute-adjustment
/// </summary>
/// <param name="TransactionId">Unique identifier of performed action.</param>
public record AbsoluteAdjustmentResponse(
	[JsonProperty("transaction_id")]
	string TransactionId);
