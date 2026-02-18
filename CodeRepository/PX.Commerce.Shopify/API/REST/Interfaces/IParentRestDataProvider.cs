using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public interface IParentRestDataProvider<T>
		where T : class
	{
		Task<T> Create(T entity);

		Task<T> Update(T entity, string id);

		Task<bool> Delete(string id);

		IAsyncEnumerable<T> GetAll(IFilter filter = null, CancellationToken cancellationToken = default);

		Task<T> GetByID(string id);
	}

	public interface ICustomerRestDataProvider<T> : IParentRestDataProvider<T>
		where T : class
	{
		Task<bool> ActivateAccount(string customerId);

		Task<bool> Delete(T entity, string customerId);

		Task<List<CustomerAddressData>> GetAddressesById(string id, CancellationToken cancellationToken = default);

		Task<T> GetByID(string customerId, bool includedMetafields = true, bool includeAllAddresses = false, CancellationToken cancellationToken = default);

		IAsyncEnumerable<T> GetByQuery(string fieldName, string value, bool includedMetafields = false, CancellationToken cancellationToken = default);

		Task<List<MetafieldData>> GetMetafieldsById(string id, CancellationToken cancellationToken = default);

		Task<T> Update(T entity);
	}

	public interface IProductRestDataProvider<T> : IParentRestDataProvider<T> where T : class
	{
		Task<T> GetByID(string productId, bool includedMetafields = false, CancellationToken cancellationToken = default);
	}

	public interface IInventoryLevelRestDataProvider<T> : IParentRestDataProvider<T> where T : class
	{
		Task<T> SetInventory(T entity);
	}
}
