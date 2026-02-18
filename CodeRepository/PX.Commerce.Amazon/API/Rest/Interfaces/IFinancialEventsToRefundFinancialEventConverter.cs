#nullable enable
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Interfaces;

/// <summary>
/// Defines an interface to convert Amazon financial events to commerce refund related financial events.
/// </summary>
public interface IFinancialEventsToRefundFinancialEventConverter : IConverter<OrderFinancialEvents, IEnumerable<RefundFinancialEvent>>
{
}
