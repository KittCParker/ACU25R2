#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest;

public interface IInboundPlanDataProvider
{
	Task<InboundPlan> GetByIdAsync(string inboundPlanId);

	IAsyncEnumerable<ReplenishmentItem> GetInboundShipmentItemsAsync(string inboundPlanId, string shipmentId, CancellationToken cancellationToken);

	Task<InventoryShipment> GetInboundShipmentAsync(string inboundPlanId, string shipmentId);

	IAsyncEnumerable<InboundPlanSummary> GetAllAsync(Filter filter, CancellationToken cancellationToken);

	IAsyncEnumerable<TransportationOption> GetInboundTransportationOptionsAsync(Filter filter, string inboundPlan, CancellationToken cancellationToken);
}
