using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ValueAddedServiceChargeEventToNonOrderFeeConverter : IConverter<ValueAddedServiceChargeEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(ValueAddedServiceChargeEvent valueAddedServiceChargeEvent)
		{
			if (valueAddedServiceChargeEvent is null)
				throw new PXArgumentException(nameof(valueAddedServiceChargeEvent), ErrorMessages.ArgumentNullException);

			if (!valueAddedServiceChargeEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(valueAddedServiceChargeEvent.TransactionAmount.CurrencyAmount),
				FeeDescription = valueAddedServiceChargeEvent.TransactionType,
				PostedDate = valueAddedServiceChargeEvent.PostedDate,
				CurrencyCode = valueAddedServiceChargeEvent.TransactionAmount.CurrencyCode
			};
		}
	}
}
