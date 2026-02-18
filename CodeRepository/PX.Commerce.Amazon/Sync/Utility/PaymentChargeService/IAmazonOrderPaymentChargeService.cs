#nullable enable
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Defines an interface to populate order-related payment charges.
/// </summary>
public interface IAmazonOrderPaymentChargeService : IPaymentChargeService<ChargeServiceParameters<IEnumerable<ShipmentEvent>>, IEnumerable<ShipmentEvent>>
{
}
