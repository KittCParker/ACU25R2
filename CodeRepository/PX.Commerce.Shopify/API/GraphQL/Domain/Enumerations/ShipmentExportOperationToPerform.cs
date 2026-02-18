#nullable enable

using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the possible operations to be performed when exporting a shipment to Shopify.
/// </summary>
[Flags]
public enum ShipmentExportOperationToPerform
{
	/// <summary>
	/// No operation will be performed.
	/// </summary>
	None = 0,

	/// <summary>
	/// Cancels an existing fulfillment on Shopify.
	/// </summary>
	CancelFulfillment = 1,

	/// <summary>
	/// Updates the tracking information for an existing fulfillment on Shopify.
	/// </summary>
	UpdateTrackingInfo = 2,

	/// <summary>
	/// Creates a new fulfillment on Shopify for the shipment.
	/// </summary>
	CreateFulfillment = 4,
}
