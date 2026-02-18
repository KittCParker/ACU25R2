using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class AdhocDisbursementEventToNonOrderFeeConverter : IConverter<AdhocDisbursementEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(AdhocDisbursementEvent adhocDisbursementEvent)
		{
			if (adhocDisbursementEvent is null)
				throw new PXArgumentException(nameof(adhocDisbursementEvent), ErrorMessages.ArgumentNullException);

			if (!adhocDisbursementEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(adhocDisbursementEvent.TransactionAmount.CurrencyAmount),
				FeeDescription = adhocDisbursementEvent.TransactionType.ToString(),
				PostedDate = adhocDisbursementEvent.PostedDate,
				CurrencyCode = adhocDisbursementEvent.TransactionAmount.CurrencyCode
			};
		}
	}
}
