namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IBCRestDataProviderFactory<T> where T : class
	{
		T CreateInstance(IBigCommerceRestClient restClient);
	}
}
