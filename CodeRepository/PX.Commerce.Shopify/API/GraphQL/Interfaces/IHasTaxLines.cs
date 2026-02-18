#nullable enable

using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an entity that contains tax line information,
/// such as a draft order or a finalized sales order.
/// </summary>
public interface IHasTaxLines
{
    /// <summary>
    /// Gets the collection of tax lines associated with the order.
    /// </summary>
    List<OrderTaxLineGQL> TaxLines { get; }
}
