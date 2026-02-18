#nullable enable

using System;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Ledger Report Data
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class LedgerReportData : BCAPIEntity
{
	/// <summary>
	/// Date of receipt
	/// </summary>
	[JsonProperty("Date")]
	public DateTime? Date { get; set; }

	/// <summary>
	/// Date and Time of receipt
	/// </summary>
	[IncludeInHash]
	[JsonProperty("Date and Time")]
	public DateTime? ReceiptDate { get; set; }

	/// <summary>
	/// Merchant SKU
	/// </summary>
	[JsonProperty("MSKU")]
	[IncludeInHash]
	public string? Sku { get; set; }

	/// <summary>
	/// ASIN
	/// </summary>
	[JsonProperty("ASIN")]
	public string? Asin { get; set; }

	/// <summary>
	/// Fullfillment Network SKU
	/// </summary>
	[JsonProperty("FNSKU")]
	public string? FnSku { get; set; }

	/// <summary>
	/// Title
	/// </summary>
	[JsonProperty("Title")]
	public string? Title { get; set; }

	/// <summary>
	/// Disposition
	/// </summary>
	[JsonProperty("Disposition")]
	public string? Disposition { get; set; }

	/// <summary>
	/// FulfillmentCenterId
	/// </summary>
	[JsonProperty("Fulfillment Center")]
	public string? FulfillmentCenterId { get; set; }

	/// <summary>
	/// FBA Shipment confirmation Id
	/// </summary>
	[JsonProperty("Reference ID")]
	public string? FBAShipmentId { get; set; }

	/// <summary>
	/// Quantity
	/// </summary>
	[IncludeInHash]
	[JsonProperty("Quantity")]
	public decimal? Quantity { get; set; }

	/// <summary>
	/// Reconciled Quantity
	/// </summary>
	[JsonProperty("Reconciled Quantity")]
	public decimal? ReconciledQuantity { get; set; }

	/// <summary>
	/// Unreconciled Quantity
	/// </summary>
	[JsonProperty("Unreconciled Quantity")]
	public decimal? UnreconciledQuantity { get; set; }

	/// <summary>
	/// Reason
	/// </summary>
	[JsonProperty("Reason")]
	public string? Reason { get; set; }

	/// <summary>
	/// Country
	/// </summary>
	[JsonProperty("Country")]
	public string? Country { get; set; }
}
