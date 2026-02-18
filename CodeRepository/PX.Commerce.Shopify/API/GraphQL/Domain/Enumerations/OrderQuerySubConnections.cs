#nullable enable

using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The sub connection should be included in the order query
/// </summary>
[Flags]
public enum OrderQuerySubConnections
{
	/// <summary>
	/// Default query configuration.
	/// </summary>
	Default = 0,

	/// <summary>
	/// Indicates whether line items to include in the order query.
	/// </summary>
	WithLineItems = 1,

	/// <summary>
	/// Indicates whether discounts to include in the order query. 
	/// </summary>
	WithDiscounts = 2,

	/// <summary>
	/// Indicates whether metafields to include in the order query.
	/// </summary>
	WithMetafields = 4,

	/// <summary>
	/// Indicates whether refund details(refund transactions, refund lineItems, etc) to include in the order query. 
	/// </summary>
	WithRefundDetails = 8,

	/// <summary>
	/// Indicates whether fulfillmentOrder with Shipping Locations information to include in the order query. 
	/// </summary>
	WithLocations = 16,

	/// <summary>
	/// Indicates whether shipping line details to include in the order query.
	/// </summary>
	WithShippingLines = 32,
}
