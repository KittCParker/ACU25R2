namespace PX.Commerce.Shopify.API.REST
{
	public interface ISPRestDataProviderFactory<T> where T : class
	{
		T CreateInstance(IShopifyRestClient restClient);
	}
}
