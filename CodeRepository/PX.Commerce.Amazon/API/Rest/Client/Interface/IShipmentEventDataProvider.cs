using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	public interface IShipmentEventDataProvider
	{
		IAsyncEnumerable<ShipmentEvent> GetListOfShipmentEventsBy(string orderId, CancellationToken cancellationToken);

		Task<ShipmentEvent> GetShipmentEventBy(string orderId, int shipmentEventId, CancellationToken cancellationToken);

		IAsyncEnumerable<ShipmentEvent> GetListOfShipmentEvents(FinancialEventsFilter filter, CancellationToken cancellationToken);
	}
}
