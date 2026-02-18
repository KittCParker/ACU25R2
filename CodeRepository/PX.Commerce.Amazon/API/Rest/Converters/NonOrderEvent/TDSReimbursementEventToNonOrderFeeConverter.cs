using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class TDSReimbursementEventToNonOrderFeeConverter : IConverter<TDSReimbursementEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(TDSReimbursementEvent tdsReimbursementEvent)
		{
			if (tdsReimbursementEvent is null)
				throw new PXArgumentException(nameof(tdsReimbursementEvent), ErrorMessages.ArgumentNullException);

			if (!tdsReimbursementEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(tdsReimbursementEvent.ReimbursedAmount.CurrencyAmount),
				FeeDescription = tdsReimbursementEvent.TDSOrderId.ToString(),
				PostedDate = tdsReimbursementEvent.PostedDate,
				CurrencyCode = tdsReimbursementEvent.ReimbursedAmount.CurrencyCode
			};
		}
	}
}
