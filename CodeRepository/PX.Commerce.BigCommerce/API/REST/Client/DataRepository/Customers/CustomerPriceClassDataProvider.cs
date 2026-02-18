using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class CustomerPriceClassRestDataProviderFactory : IBCRestDataProviderFactory<IParentRestDataProvider<CustomerGroupData>>
	{
		public virtual IParentRestDataProvider<CustomerGroupData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new CustomerPriceClassRestDataProvider(restClient);
		}
	}

	public class CustomerPriceClassRestDataProvider : RestDataProviderV2, IParentRestDataProvider<CustomerGroupData>
	{
		protected override string GetListUrl { get; } = "v2/customer_groups";

		protected override string GetSingleUrl { get; } = "v2/customer_groups/{id}";

		public CustomerPriceClassRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
			_restClient = restClient;
		}

		public virtual async Task<CustomerGroupData> Create(CustomerGroupData group)
		{
			var newGroup = await Create<CustomerGroupData>(group);
			return newGroup;
		}

		public virtual async Task<CustomerGroupData> Update(CustomerGroupData group, string id)
		{
			var segments = MakeUrlSegments(id);
			return await Update(group, segments);
		}

		public virtual async IAsyncEnumerable<CustomerGroupData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
		{
			await foreach(var data in GetAll<CustomerGroupData>(filter, cancellationToken: cancellationToken))
				yield return data;
		}

		public virtual async Task<CustomerGroupData> GetByID(string id)
		{
			var segments = MakeUrlSegments(id);
			return await GetByID<CustomerGroupData>(segments);
		}

		public virtual async Task<bool> Delete(string id) => throw new System.NotImplementedException();

		public virtual async Task<bool> Delete(string id, CustomerGroupData entity) => throw new System.NotImplementedException();
	}
}
