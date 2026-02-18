using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with customers in an external system.
/// </summary>
public interface ICustomerGQLDataProvider : IGQLDataProviderBase
{
	/// <summary>
	/// Create a new customer in the store.
	/// </summary>
	/// <param name="customerDataGQL"></param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The created customer.</returns>
	public Task<CustomerDataGQL> CreateCustomerAsync(CustomerDataGQL customerDataGQL, CancellationToken cancellationToken = default);

	/// <summary>
	/// Update a customer in the store.
	/// </summary>
	/// <param name="customerDataGQL"></param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The updated customer.</returns>
	public Task<CustomerDataGQL> UpdateCustomerAsync(CustomerDataGQL customerDataGQL, CancellationToken cancellationToken = default);

	/// <summary>
	/// Update the default address of the customer in the store.
	/// </summary>
	/// <param name="customerId">The id of the customer</param>
	/// <param name="addressId">The new default address id</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The customer.</returns>
	public Task<CustomerDataGQL> UpdateCustomerDefaultAddressAsync(string customerId, string addressId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get customers.
	/// </summary>
	/// <param name="filter">filter to query specific customers</param>
	/// <param name="sortKeyFieldName">The field name for sorting.</param>
	/// <param name="graphQLQueryOptions">Configuration options to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The list of customers.</returns>
	public IAsyncEnumerable<CustomerDataGQL> GetCustomersAsync(IGQLFilter filter, string sortKeyFieldName = OrderSortKeys.UpdatedAt,
		GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default);

	/// <summary>
	/// Get the customer by ID.
	/// </summary>
	/// <param name="id">The id of the customer</param>
	/// <param name="includedMetaFields"> to specifiy whether to include metafields</param>
	/// <param name="graphQLQueryOptions">Configuration options to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The matching customer.</returns>
	public Task<CustomerDataGQL> GetCustomerByIDAsync(string id, bool includedMetaFields = false,
		GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default);
}
