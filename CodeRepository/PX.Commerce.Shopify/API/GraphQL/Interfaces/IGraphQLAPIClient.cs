using PX.Commerce.Core;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for executing GraphQL queries to an external GraphQL API.
	/// </summary>
	public interface IGraphQLAPIClient
	{
		/// <summary>
		/// Prepares and sends the query to the GraphQL API and returns the results or an exception.
		/// </summary>
		/// <typeparam name="TQueryRoot">The <see cref="BCAPIEntity"/> type to be fetched.</typeparam>
		/// <param name="query">The query to send.</param>
		/// <param name="queryCost">The cost point of the query</param>
		/// <param name="variables">Variables to include in the request</param>
		/// <param name="cancellationToken">Cancellation token for the task.</param>
		/// <returns>A Task containing the response as an instance of <typeparamref name="TQueryRoot"/>.</returns>
		Task<TQueryRoot> ExecuteAsync<TQueryRoot>(string query, int queryCost, Dictionary<string, object> variables,
			CancellationToken cancellationToken = default);

		/// <summary>
		/// Prepares and sends the query to the GraphQL API and returns the results or an exception.
		/// </summary>
		/// <typeparam name="TQueryRoot">The <see cref="BCAPIEntity"/> type to be fetched.</typeparam>
		/// <param name="query">The query to send.</param>
		/// <param name="queryCost">The cost point of the query</param>
		/// <param name="variables">Variables to include in the request</param>
		/// <param name="cancellationToken">Cancellation token for the task.</param>
		/// <returns>A Task containing the response as an instance of <typeparamref name="TQueryRoot"/> and the headers from the request.</returns>
		Task<(TQueryRoot externData, HttpResponseHeaders httpResponseHeaders)> ExecuteAsyncWithHeaders<TQueryRoot>(string query, int queryCost, Dictionary<string, object> variables,
			CancellationToken cancellationToken = default);
	}
}
