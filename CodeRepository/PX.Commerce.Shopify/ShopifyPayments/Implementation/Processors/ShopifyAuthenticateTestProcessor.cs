using PX.Commerce.Shopify.API.REST;
using PX.Data;
using System;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.ShopifyPayments
{
	public class ShopifyAuthenticateTestProcessor : ShopifyPaymentsDataProvider
	{		
		public ShopifyAuthenticateTestProcessor(IShopifyRestClient restClient) : base(restClient)
		{
		}

		public async Task TestCredentials()
		{
			try
			{
				StoreRestDataProvider restClient = new StoreRestDataProvider(ShopifyRestClient);
				StoreData store = null;

				try
				{
					// TODO AC-271121: If the test connection should be done in the same way, then
					// then please use ShopGQLDataProvider.GetShop when creating the ShopifyAuthenticateTestProcessor from ShopifyPaymentsGraphQLDataProvider.
					store =await restClient.Get();
				}
				catch (NullReferenceException)
				{
					// Do nothing
				}

				if (store == null || store.Id == null)
					throw new PXException(ShopifyMessages.TestConnectionStoreNotFound);
			}
			catch (Exception ex)
			{
				ErrorHandler(ex);
				throw;
			}
		}
	}
}
