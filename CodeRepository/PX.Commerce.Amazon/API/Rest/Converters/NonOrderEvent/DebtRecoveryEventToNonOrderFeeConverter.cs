using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class DebtRecoveryEventToNonOrderFeeConverter : IConverter<DebtRecoveryEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(DebtRecoveryEvent debtRecoveryEvent)
		{
			if (debtRecoveryEvent is null)
				throw new PXArgumentException(nameof(debtRecoveryEvent), ErrorMessages.ArgumentNullException);

			if (debtRecoveryEvent.IsRecoveryValid)
			{
				yield return new NonOrderFee
				{
					Amount = System.Convert.ToDecimal(debtRecoveryEvent.RecoveryAmount.CurrencyAmount),
					FeeDescription = debtRecoveryEvent.DebtRecoveryType,
					CurrencyCode = debtRecoveryEvent.RecoveryAmount.CurrencyCode
				};
			}
		}
	}
}
