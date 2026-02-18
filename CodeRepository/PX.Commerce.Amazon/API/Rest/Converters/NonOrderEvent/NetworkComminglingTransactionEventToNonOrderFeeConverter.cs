using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class NetworkComminglingTransactionEventToNonOrderFeeConverter : IConverter<NetworkComminglingTransactionEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(NetworkComminglingTransactionEvent networkComminglingTransactionEvent)
		{
			if (networkComminglingTransactionEvent is null)
				throw new PXArgumentException(nameof(networkComminglingTransactionEvent), ErrorMessages.ArgumentNullException);

			if (!networkComminglingTransactionEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(networkComminglingTransactionEvent.TaxAmount.CurrencyAmount) + System.Convert.ToDecimal(networkComminglingTransactionEvent.TaxExclusiveAmount.CurrencyAmount),
				FeeDescription = networkComminglingTransactionEvent.TransactionType,
				PostedDate = networkComminglingTransactionEvent.PostedDate,
				CurrencyCode = networkComminglingTransactionEvent.TaxAmount.CurrencyCode
			};
		}
	}
}
