using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ProductAdsPaymentEventToNonOrderFeeConverter : IConverter<ProductAdsPaymentEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(ProductAdsPaymentEvent productAdsPaymentEvent)
		{
			if (productAdsPaymentEvent is null)
				throw new PXArgumentException(nameof(productAdsPaymentEvent), ErrorMessages.ArgumentNullException);

			if (!productAdsPaymentEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(productAdsPaymentEvent.TransactionValue.CurrencyAmount),
				FeeDescription = productAdsPaymentEvent.TransactionType,
				PostedDate = productAdsPaymentEvent.PostedDate,
				CurrencyCode = productAdsPaymentEvent.TransactionValue.CurrencyCode
			};
		}
	}
}
