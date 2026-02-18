using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public interface IStoreRestDataProvider
	{
		Task<StoreData> Get(CancellationToken cancellationToken = default);

		Task<List<ShippingZoneData>> GetShippingZones(CancellationToken cancellationToken = default);
	}
}
