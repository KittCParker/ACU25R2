using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class TaxWithholdingEventToNonOrderFeeConverter : IConverter<TaxWithholdingEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(TaxWithholdingEvent taxWithholdingEvent)
		{
			if (taxWithholdingEvent is null)
				throw new PXArgumentException(nameof(taxWithholdingEvent), ErrorMessages.ArgumentNullException);

			if (!taxWithholdingEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(taxWithholdingEvent.WithheldAmount.CurrencyAmount),
				FeeDescription = nameof(TaxWithholdingEvent),
				PostedDate = taxWithholdingEvent.PostedDate,
				CurrencyCode = taxWithholdingEvent.WithheldAmount.CurrencyCode
			};
		}
	}
}
