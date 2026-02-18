
namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for creating a Shopify GraphQL API service.
	/// </summary>
	public interface ISPGraphQLAPIClientFactory
	{
		/// <summary>
		/// Returns a Shopify GraphQL API client for the specified store.
		/// </summary>
		/// <param name="binding">The binding of the store to return the binding for.</param>
		/// <returns>The GraphQL API Client for the specified store.</returns>
		SPGraphQLAPIClient GetClient(BCBindingShopify binding, string apiVersion = null);
	}
}
