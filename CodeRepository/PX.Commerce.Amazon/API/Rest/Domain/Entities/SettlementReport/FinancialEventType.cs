#nullable enable

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Holds the financial event types.
/// </summary>
public enum FinancialEventType
{
	/// <summary>
	/// Defines an order-related event type.
	/// </summary>
	OrderEvent = 0,

	/// <summary>
	/// Defines a refund-related event type.
	/// </summary>
	RefundEvent = 1,

	/// <summary>
	/// Defines an other event type.
	/// </summary>
	Other = 2
}
