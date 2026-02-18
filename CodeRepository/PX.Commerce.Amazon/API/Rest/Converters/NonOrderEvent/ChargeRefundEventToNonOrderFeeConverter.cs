using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ChargeRefundEventToNonOrderFeeConverter : IConverter<ChargeRefundEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(ChargeRefundEvent chargeRefundEvent)
		{
			if (chargeRefundEvent is null)
				throw new PXArgumentException(nameof(chargeRefundEvent), ErrorMessages.ArgumentNullException);

			if (!chargeRefundEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(chargeRefundEvent.ChargeRefundTransaction.ChargeAmount.CurrencyAmount),
				FeeDescription = chargeRefundEvent.ChargeRefundTransaction.ChargeType,
				PostedDate = chargeRefundEvent.PostedDate,
				CurrencyCode = chargeRefundEvent.ChargeRefundTransaction.ChargeAmount.CurrencyCode
			};
		}
	}
}
