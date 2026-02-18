#nullable enable
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Interfaces;

/// <summary>
/// Defines an interface to convert Amazon financial events to commerce order related financial events.
/// </summary>
public interface IFinancialEventsToOrderFinancialEventConverter : IConverter<OrderFinancialEvents, IEnumerable<OrderFinancialEvent>>
{
}
