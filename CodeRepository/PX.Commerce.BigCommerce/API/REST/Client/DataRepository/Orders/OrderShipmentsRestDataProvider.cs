using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderShipmentsRestDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<OrdersShipmentData>>
	{
		public virtual IChildRestDataProvider<OrdersShipmentData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new OrderShipmentsRestDataProvider(restClient);
		}
	}

	public class OrderShipmentsRestDataProvider : RestDataProviderV2, IChildRestDataProvider<OrdersShipmentData>
    {
        protected override string GetListUrl { get; }   = "v2/orders/{parent_id}/shipments";
        protected override string GetSingleUrl { get; } = "v2/orders/{parent_id}/shipments/{id}";

        public OrderShipmentsRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        public virtual async IAsyncEnumerable<OrdersShipmentData> GetAll(string parentId, CancellationToken cancellationToken = default)
        {
            var segments = MakeParentUrlSegments(parentId);
            await foreach(var data in GetAll<OrdersShipmentData>(null, segments, cancellationToken: cancellationToken))
				yield return data;
        }

		public virtual async Task<OrdersShipmentData> GetByID(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await GetByID<OrdersShipmentData>(segments);
        }

		/// <remarks>
		/// Presuming that a valid carrier code is used, a tracking link is generated if either shipping_provider or tracking_carrier is supplied alongside a tracking number.<br/>
		/// Providing only the tracking number will result in an unclickable text in the customer facing email.
		/// Acceptable values for shipping_provider include an empty string (""), auspost, canadapost, endicia, usps, fedex, royalmail, ups, upsready, upsonline, or shipperhq.
		/// Acceptable values for tracking_carrier include an empty string ("") or one of the valid <see href="https://github.com/bigcommerce/dev-docs/blob/master/assets/csv/tracking_carrier_values.csv">tracking-carrier values.</see>
		/// </remarks>
		public virtual async Task<OrdersShipmentData> Create(OrdersShipmentData entity, string parentId)
        {
            var segments = MakeParentUrlSegments(parentId);
            return await base.Create(entity, segments);
        }

		public virtual async Task<OrdersShipmentData> Update(OrdersShipmentData entity, string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await Update(entity, segments);
        }

		public virtual async Task<bool> Delete(string id, string parentId)
        {
            var segments = MakeUrlSegments(id, parentId);
            return await Delete(segments);
        }
    }
}
