#nullable enable
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Interfaces;

/// <summary>
/// Defines an interface to convert Amazon financial events to commerce non-order related financial events.
/// </summary>
public interface IAbsAmountFinancialEventsToNonOrderFinancialEventConverter : IConverter<NonOrderFinancialEvents, IEnumerable<NonOrderFee>>
{
}
