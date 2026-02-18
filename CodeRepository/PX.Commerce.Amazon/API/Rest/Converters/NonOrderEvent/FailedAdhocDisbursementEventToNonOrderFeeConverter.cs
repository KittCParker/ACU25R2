using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class FailedAdhocDisbursementEventToNonOrderFeeConverter : IConverter<FailedAdhocDisbursementEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(FailedAdhocDisbursementEvent failedAdhocDisbursementEvent)
		{
			if (failedAdhocDisbursementEvent is null)
				throw new PXArgumentException(nameof(failedAdhocDisbursementEvent), ErrorMessages.ArgumentNullException);

			if (!failedAdhocDisbursementEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(failedAdhocDisbursementEvent.TransferAmount.CurrencyAmount),
				FeeDescription = failedAdhocDisbursementEvent.FundsTransfersType.ToString(),
				PostedDate = failedAdhocDisbursementEvent.PostedDate,
				CurrencyCode = failedAdhocDisbursementEvent.TransferAmount.CurrencyCode
			};
		}
	}
}
