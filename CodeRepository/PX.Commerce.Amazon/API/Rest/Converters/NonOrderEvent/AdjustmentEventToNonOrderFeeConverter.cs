using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class AdjustmentEventToNonOrderFeeConverter : IConverter<AdjustmentEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(AdjustmentEvent adjustmentEvent)
		{
			if (adjustmentEvent is null)
				throw new PXArgumentException(nameof(adjustmentEvent), ErrorMessages.ArgumentNullException);

			if (!adjustmentEvent.IsValid)
				yield break;

			bool isFinancialGroupBeginingBalance = adjustmentEvent.AdjustmentType == AmazonConstants.BeginingBalanceAdjustmentType;
			if (isFinancialGroupBeginingBalance)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(adjustmentEvent.AdjustmentAmount.CurrencyAmount),
				FeeDescription = adjustmentEvent.AdjustmentType,
				PostedDate = adjustmentEvent.PostedDate,
				CurrencyCode = adjustmentEvent.AdjustmentAmount.CurrencyCode
			};
		}
	}
}
