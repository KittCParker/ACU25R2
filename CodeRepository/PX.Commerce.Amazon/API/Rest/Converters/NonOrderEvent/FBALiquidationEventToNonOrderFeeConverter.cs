using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class FBALiquidationEventToNonOrderFeeConverter : IConverter<FBALiquidationEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(FBALiquidationEvent fbaLiquidationEvent)
		{
			if (fbaLiquidationEvent is null)
				throw new PXArgumentException(nameof(fbaLiquidationEvent), ErrorMessages.ArgumentNullException);

			if (!fbaLiquidationEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(fbaLiquidationEvent.LiquidationProceedsAmount.CurrencyAmount) + System.Convert.ToDecimal(fbaLiquidationEvent.LiquidationFeeAmount.CurrencyAmount),
				FeeDescription = fbaLiquidationEvent.OriginalRemovalOrderId.ToString(),
				PostedDate = fbaLiquidationEvent.PostedDate,
				CurrencyCode = fbaLiquidationEvent.LiquidationProceedsAmount.CurrencyCode
			};
		}
	}
}
