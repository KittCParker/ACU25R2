using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class SellerDealPaymentEventToNonOrderFeeConverter : IConverter<SellerDealPaymentEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(SellerDealPaymentEvent sellerDealPaymentEvent)
		{
			if (sellerDealPaymentEvent is null)
				throw new PXArgumentException(nameof(sellerDealPaymentEvent), ErrorMessages.ArgumentNullException);

			if (!sellerDealPaymentEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(sellerDealPaymentEvent.TotalAmount.CurrencyAmount),
				FeeDescription = sellerDealPaymentEvent.FeeType.ToString(),
				PostedDate = sellerDealPaymentEvent.PostedDate,
				CurrencyCode = sellerDealPaymentEvent.TotalAmount.CurrencyCode
			};
		}
	}
}
