using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class LoanServicingEventToNonOrderFeeConverter : IConverter<LoanServicingEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(LoanServicingEvent loanServicingEvent)
		{
			if (loanServicingEvent is null)
				throw new PXArgumentException(nameof(loanServicingEvent), ErrorMessages.ArgumentNullException);

			if (!loanServicingEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(loanServicingEvent.LoanAmount.CurrencyAmount),
				FeeDescription = loanServicingEvent.SourceBusinessEventType,
				CurrencyCode = loanServicingEvent.LoanAmount.CurrencyCode
			};
		}
	}
}
