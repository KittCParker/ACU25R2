using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class SellerReviewEnrollmentPaymentEventToNonOrderFeeConverter : IConverter<SellerReviewEnrollmentPaymentEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		private readonly IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter;

		public SellerReviewEnrollmentPaymentEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter, IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter)
		{
			this.feeComponentConverter = feeComponentConverter;
			this.chargeComponentConverter = chargeComponentConverter;
		}

		public IEnumerable<NonOrderFee> Convert(SellerReviewEnrollmentPaymentEvent sellerReviewEnrollmentPaymentEvent)
		{
			if (sellerReviewEnrollmentPaymentEvent is null)
				throw new PXArgumentException(nameof(sellerReviewEnrollmentPaymentEvent), ErrorMessages.ArgumentNullException);

			if (sellerReviewEnrollmentPaymentEvent.FeeComponent != null && sellerReviewEnrollmentPaymentEvent.FeeComponent.IsValid)
				yield return this.feeComponentConverter.Convert(sellerReviewEnrollmentPaymentEvent.FeeComponent);

			if (sellerReviewEnrollmentPaymentEvent.ChargeComponent != null && sellerReviewEnrollmentPaymentEvent.ChargeComponent.IsValid)
				yield return this.chargeComponentConverter.Convert(sellerReviewEnrollmentPaymentEvent.ChargeComponent);
		}
	}
}
