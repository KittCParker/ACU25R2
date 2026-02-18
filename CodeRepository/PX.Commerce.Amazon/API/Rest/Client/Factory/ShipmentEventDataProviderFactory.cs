using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class ShipmentEventDataProviderFactory : IShipmentEventDataProviderFactory
	{
		public IShipmentEventDataProvider CreateInstance(IOrderFinanceEventsDataProvider financeEventsDataProvider) => new ShipmentEventDataProvider(financeEventsDataProvider);
	}
}
