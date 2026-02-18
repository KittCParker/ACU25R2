using PX.CCProcessingBase.Interfaces.V2;
using PX.Commerce.Shopify.API.REST;
using PX.Data;

namespace PX.Commerce.Shopify.ShopifyPayments
{
	public class ShopifyProfileCreator : ShopifyPaymentsDataProvider, ICCProfileCreator
	{
		public ShopifyProfileCreator(IShopifyRestClient restClient) : base(restClient)
		{
		}

		public TranProfile GetOrCreatePaymentProfileFromTransaction(string transactionId, CreateTranPaymentProfileParams cParams)
        {
            throw new PXException(ShopifyPluginMessages.TheMethodXIsNotImplementedInTheX, nameof(ICCProfileCreator) + "." + nameof(GetOrCreatePaymentProfileFromTransaction), ShopifyPluginMessages.APIPluginDisplayName);
        }
    }
}
