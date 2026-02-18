using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class CapacityReservationBillingEventToNonOrderFeeConverter : IConverter<CapacityReservationBillingEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(CapacityReservationBillingEvent capacityReservationBillingEvent)
		{
			if (capacityReservationBillingEvent is null)
				throw new PXArgumentException(nameof(capacityReservationBillingEvent), ErrorMessages.ArgumentNullException);

			if (!capacityReservationBillingEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(capacityReservationBillingEvent.TransactionAmount.CurrencyAmount),
				FeeDescription = capacityReservationBillingEvent.TransactionType,
				PostedDate = capacityReservationBillingEvent.PostedDate,
				CurrencyCode = capacityReservationBillingEvent.TransactionAmount.CurrencyCode
			};
		}
	}
}
