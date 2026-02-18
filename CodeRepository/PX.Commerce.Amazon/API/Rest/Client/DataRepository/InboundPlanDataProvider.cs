#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

internal class InboundPlanDataProvider : RestDataProviderBase, IInboundPlanDataProvider
{
	public InboundPlanDataProvider(IAmazonRestClient restClient) : base(restClient)
	{
	}

	protected override string GetListUrl { get; } = "/inbound/fba/2024-03-20/inboundPlans";

	protected override string GetSingleUrl { get; } = "/inbound/fba/2024-03-20/inboundPlans/{id}";

	private string GetInboundShipmentByIdUrl { get; } = "inbound/fba/2024-03-20/inboundPlans/{parent_id}/shipments/{id}";

	private string GetInboundShipmentItemsUrl { get; } = "/inbound/fba/2024-03-20/inboundPlans/{parent_id}/shipments/{id}/items";

	private string GetInboundTransportationOptions { get; } = "/inbound/fba/2024-03-20/inboundPlans/{id}/transportationOptions";

	public async IAsyncEnumerable<InboundPlanSummary> GetAllAsync(Filter filter, CancellationToken cancellationToken)
	{
		FilterInboundPlan filterInbound = (FilterInboundPlan)filter;
		await foreach (var item in base.GetAll<InboundPlanSummary, ListInboundPlansResponse>(filter, cancellationToken: cancellationToken))
		{
			if (item.LastUpdatedAt.ToDate() < filterInbound?.LastModifiedAfter)
			{
				yield break;
			}

			yield return item;
		}
	}

	public async Task<InboundPlan> GetByIdAsync(string inboundPlanId)
	{
		return await base.GetByID<InboundPlan>(urlSegments: MakeUrlSegments(inboundPlanId));
	}

	public async Task<InventoryShipment> GetInboundShipmentAsync(string inboundPlanId, string shipmentId)
	{
		return await base.GetByID<InventoryShipment>(urlSegments: MakeUrlSegments(shipmentId, inboundPlanId), GetInboundShipmentByIdUrl);
	}

	public async IAsyncEnumerable<ReplenishmentItem> GetInboundShipmentItemsAsync(string inboundPlanId, string shipmentId, CancellationToken cancellationToken)
	{
		await foreach (var item in base.GetAll<ReplenishmentItem, ListInboundPlanShipmentItemsResponse>(urlSegments: MakeUrlSegments(shipmentId, inboundPlanId), url: GetInboundShipmentItemsUrl, cancellationToken: cancellationToken))
		{
			yield return item;
		}
	}

	public async IAsyncEnumerable<TransportationOption> GetInboundTransportationOptionsAsync(Filter filter, string inboundPlanId, CancellationToken cancellationToken)
	{
		await foreach (var item in base.GetAll<TransportationOption, ListTransportationOptionsResponse>(filter, urlSegments: MakeUrlSegments(inboundPlanId), url: GetInboundTransportationOptions, cancellationToken: cancellationToken))
		{
			yield return item;
		}
	}
}
