using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for instantiating implementations of ISPGraphQLDataProvider.
	/// </summary>
	public interface ISPGraphQLDataProviderFactory<out TDataProvider>
	{
		/// <summary>
		///	Creates an instance of <typeparamref name="TDataProvider"/> with <paramref name="graphQLAPIService"/> and returns it.
		/// </summary>
		/// <param name="graphQLAPIService">The <see cref="ISPGraphQLAPIService"/> the instance of
		/// <typeparamref name="TDataProvider"/> will use.</param>
		/// <param name="mapper">The AutoMapper instance.</param>
		/// <returns>A reference to the created <see cref="SPGraphQLDataProvider"/>.</returns>
		TDataProvider GetProvider(IGraphQLAPIClient graphQLAPIService, IMapper mapper);
	}
}
