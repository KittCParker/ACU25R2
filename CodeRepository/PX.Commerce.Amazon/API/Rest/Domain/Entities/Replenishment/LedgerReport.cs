#nullable enable

using System;
using System.Collections.Generic;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Ledger Report summary
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class LedgerReport :BCAPIEntity
{
	/// <summary>
	/// Receipt Date ordered by desc
	/// </summary>
	[IncludeInHash]
	public DateTime? ReceiptDate { get; set; }

	/// <summary>
	/// FBA Shipment confirmation ID
	/// </summary>
	public string? FBAShipmentId { get; set; }

	/// <summary>
	/// Inventory Shipment Summary
	/// </summary>
	public ShipmentSummary? InventoryShipment { get; set; }

	/// <summary>
	/// Legder Report Data By Inventory
	/// </summary>
	[IncludeInHash]
	public List<LedgerReportData>? LegderReportDataByInventory { get; set; }
}
