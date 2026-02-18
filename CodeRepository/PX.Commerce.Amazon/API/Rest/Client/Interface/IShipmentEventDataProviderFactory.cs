using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	public interface IShipmentEventDataProviderFactory
	{
		IShipmentEventDataProvider CreateInstance(IOrderFinanceEventsDataProvider financeEventsDataProvider);
	}
}
