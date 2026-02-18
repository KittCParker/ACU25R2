namespace PX.Commerce.Shopify.API.REST
{
	/// <summary>
	/// Shopify Rest Client Factory
	/// </summary>
	public interface IShopifyRestClientFactory
	{
		/// <summary>
		/// To Get shopfy restclient
		/// </summary>
		/// <param name="binding"></param>
		/// <returns></returns>
		IShopifyRestClient GetRestClient(BCBindingShopify binding);
	}
}
