using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class CouponPaymentEventToNonOrderFeeConverter : IConverter<CouponPaymentEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		private readonly IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter;

		public CouponPaymentEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter, IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter)
		{
			this.feeComponentConverter = feeComponentConverter;
			this.chargeComponentConverter = chargeComponentConverter;
		}

		public IEnumerable<NonOrderFee> Convert(CouponPaymentEvent couponPaymentEvent)
		{
			if (couponPaymentEvent is null)
				throw new PXArgumentException(nameof(couponPaymentEvent), ErrorMessages.ArgumentNullException);

			if (couponPaymentEvent.FeeComponent != null && couponPaymentEvent.FeeComponent.IsValid)
				yield return this.feeComponentConverter.Convert(couponPaymentEvent.FeeComponent);

			if (couponPaymentEvent.ChargeComponent != null && couponPaymentEvent.ChargeComponent.IsValid)
				yield return this.chargeComponentConverter.Convert(couponPaymentEvent.ChargeComponent);
		}
	}
}
