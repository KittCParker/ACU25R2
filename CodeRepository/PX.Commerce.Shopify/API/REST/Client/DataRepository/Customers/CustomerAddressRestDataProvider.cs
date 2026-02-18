using PX.Commerce.Core.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public class CustomerAddressRestDataProviderFactory : ISPRestDataProviderFactory<IChildRestDataProvider<CustomerAddressData>>
	{
		public virtual IChildRestDataProvider<CustomerAddressData> CreateInstance(IShopifyRestClient restClient) => new CustomerAddressRestDataProvider(restClient);
	}

	public class CustomerAddressRestDataProvider : RestDataProviderBase, IChildRestDataProvider<CustomerAddressData>
	{
		protected override string GetListUrl { get; } = "customers/{parent_id}/addresses.json";
		protected override string GetSingleUrl { get; } = "customers/{parent_id}/addresses/{id}.json";
		protected override string GetSearchUrl => throw new NotImplementedException();

		public CustomerAddressRestDataProvider(IShopifyRestClient restClient)
			: base(restClient)
		{ }

		public virtual async  Task<CustomerAddressData> Create(CustomerAddressData entity, string customerId)
		{
			var segments = MakeParentUrlSegments(customerId);
			return await Create<CustomerAddressData, CustomerAddressResponse>(entity, segments);
		}

		public virtual async Task<CustomerAddressData> Update(CustomerAddressData entity, string customerId, string addressId)
		{
			var segments = MakeUrlSegments(addressId, customerId);
			return await Update<CustomerAddressData, CustomerAddressResponse>(entity, segments);
		}

		public virtual async Task<bool> Delete(string customerId, string addressId)
		{
			var segments = MakeUrlSegments(addressId, customerId);
			return await Delete(segments);
		}

		public virtual async IAsyncEnumerable<CustomerAddressData> GetAll(string customerId, IFilter filter = null, CancellationToken cancellationToken = default)
		{
			var segments = MakeParentUrlSegments(customerId);
			 await foreach(var data in GetAll<CustomerAddressData, CustomerAddressesResponse>(filter, segments, cancellationToken))
				yield return data;
		}

		public virtual async Task<CustomerAddressData> GetByID(string customerId, string addressId)
		{
			var segments = MakeUrlSegments(addressId, customerId);
			return await GetByID<CustomerAddressData, CustomerAddressResponse>(segments);
		}

		public IAsyncEnumerable<CustomerAddressData> GetAllWithoutParent(IFilter filter = null)
		{
			throw new NotImplementedException();
		}
	}
}
