#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides functionality for performing CRUD tasks with shop in an external system.
/// </summary>
public interface IShopGQLDataProvider
{
	/// <summary>
	/// Returns the Shop resource corresponding to the access token used in the request. The Shop resource contains business and store management settings for the shop.
	/// </summary>
	/// <param name="graphQLQueryConfig">Configuration flags to be user in query builder.</param>
	/// <param name="cancellationToken">Cancellation token for the operation.</param>
	/// <returns>The retrieved shop data.</returns>
	Task<ShopGQL?> GetShop(GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default);

	/// <summary>
	/// Return the list of PaymentTermsTemplateGQL data from Shopify
	/// </summary>
	/// <param name="options">GraphQL query options.</param>
	/// <param name="cancellationToken">Token for task cancellation.</param>
	/// <returns>The list of PaymentTermsTemplateGQL data</returns>
	Task<List<PaymentTermsTemplateGQL>> GetPaymentTermsTemplateList(GraphQLQueryOptions? options = null, CancellationToken cancellationToken = default);
}
