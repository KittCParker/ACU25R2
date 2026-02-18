using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Base interface for Shopify GraphQL Data providers.
	/// </summary>
	public interface IGQLDataProviderBase
	{
		/// <summary>
		/// As of API version 2020-01, Storefront and Admin GraphQL requests return errors if any input array is supplied with more than 250 objects.
		/// </summary>
		/// <remarks><see href="https://shopify.dev/changelog/graphql-input-objects-limited-to-250-items"/></remarks>
		/// <returns>Max input size allowed by Shopify.</returns>
		int GetMaxInputSize();

		/// <summary>
		/// Get the single object data that inherited from Node interface
		/// </summary>
		/// <typeparam name="TEntityData">The single object that inherited from Node interface</typeparam>
		/// <param name="id">The integer ID for the single object</param>
		/// <param name="queryOptions">The queryOptions provides the option to set up the variable of arguments, included fields, excluded fields and GraphQLQueryBuilderConfig </param>
		/// <param name="cancellationToken">The cancellation token</param>
		/// <returns>The requested entity data.</returns>
		Task<TEntityData> GetSingleNodeByIdAsync<TEntityData>(string id, GraphQLQueryOptions queryOptions = null, CancellationToken cancellationToken = default)
			where TEntityData : BCAPIEntity, INode, new();
	}
}
