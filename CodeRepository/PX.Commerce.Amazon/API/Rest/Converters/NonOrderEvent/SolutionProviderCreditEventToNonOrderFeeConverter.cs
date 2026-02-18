using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class SolutionProviderCreditEventToNonOrderFeeConverter : IConverter<SolutionProviderCreditEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(SolutionProviderCreditEvent solutionProviderCreditEvent)
		{
			if (solutionProviderCreditEvent is null)
				throw new PXArgumentException(nameof(solutionProviderCreditEvent), ErrorMessages.ArgumentNullException);

			if (!solutionProviderCreditEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(solutionProviderCreditEvent.TransactionAmount.CurrencyAmount),
				FeeDescription = solutionProviderCreditEvent.ProviderTransactionType,
				PostedDate = solutionProviderCreditEvent.TransactionCreationDate,
				CurrencyCode = solutionProviderCreditEvent.TransactionAmount.CurrencyCode
			};
		}
	}
}
