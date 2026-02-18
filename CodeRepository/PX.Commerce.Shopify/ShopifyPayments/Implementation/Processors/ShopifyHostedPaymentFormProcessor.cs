using PX.CCProcessingBase.Interfaces.V2;
using PX.Commerce.Shopify.API.REST;
using PX.Data;
using ProcessingInput = PX.CCProcessingBase.Interfaces.V2.ProcessingInput;

namespace PX.Commerce.Shopify.ShopifyPayments
{
	public class ShopifyHostedPaymentFormProcessor : ShopifyPaymentsDataProvider, ICCHostedPaymentFormProcessor
	{
		public ShopifyHostedPaymentFormProcessor(IShopifyRestClient restClient) : base(restClient)
		{
		}

		public HostedFormData GetDataForPaymentForm(ProcessingInput inputData)
        {
            throw new PXException(ShopifyPluginMessages.TheMethodXIsNotImplementedInTheX, nameof(ICCHostedPaymentFormProcessor) + "." + nameof(GetDataForPaymentForm), ShopifyPluginMessages.APIPluginDisplayName);
        }
    }
}
