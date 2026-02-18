namespace PX.Commerce.BigCommerce.API.REST
{
	/// <summary>
	/// BC rest client factory
	/// </summary>
	public interface IBCRestClientFactory
	{
		/// <summary>
		/// Get bigcommerce client
		/// </summary>
		/// <param name="binding"></param>
		/// <returns></returns>
		IBigCommerceRestClient GetRestClient(BCBindingBigCommerce binding);
	}
}
