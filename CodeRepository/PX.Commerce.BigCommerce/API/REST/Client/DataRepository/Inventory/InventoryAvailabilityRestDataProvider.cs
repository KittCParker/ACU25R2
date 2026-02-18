#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST.Inventory;

/// <inheritdoc />
public class InventoryAvailabilityRestDataProvider : IInventoryAvailabilityRestDataProvider
{
	private readonly IBigCommerceRestClient _restClient;

	public InventoryAvailabilityRestDataProvider(IBigCommerceRestClient restClient)
	{
		_restClient = restClient;
	}

	/// <inheritdoc />
	public async Task<AbsoluteAdjustmentResponse> MakeAbsoluteAdjustment(AbsoluteAdjustmentRequest request, CancellationToken token = default)
	{
		const string url = "v3/inventory/adjustments/absolute";

		var httpRequest = _restClient.MakeHttpRequest(url);
		var response =
			await _restClient.Put<AbsoluteAdjustmentRequest, AbsoluteAdjustmentResponse>(httpRequest, request, token);

		return response;
	}
}
