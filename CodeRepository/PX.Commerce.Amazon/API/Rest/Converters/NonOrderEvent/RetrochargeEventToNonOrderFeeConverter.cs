using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class RetrochargeEventToNonOrderFeeConverter : IConverter<RetrochargeEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter;

		public RetrochargeEventToNonOrderFeeConverter(IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter) =>
			this.chargeComponentConverter = chargeComponentConverter;

		public IEnumerable<NonOrderFee> Convert(RetrochargeEvent retrochargeEvent)
		{
			if (retrochargeEvent is null)
				throw new PXArgumentException(nameof(retrochargeEvent), ErrorMessages.ArgumentNullException);

			if (!retrochargeEvent.IsValid)
				yield break;

			foreach (TaxWithheldComponent taxWithheldComponent in retrochargeEvent.RetrochargeTaxWithheldList ?? [])
			{
				if (!taxWithheldComponent.IsValid)
					continue;

				foreach (ChargeComponent chargeComponent in taxWithheldComponent.TaxesWithheld.Where(chargeComponent => chargeComponent.IsValid))
					yield return this.chargeComponentConverter.Convert(chargeComponent);
			}

			if (retrochargeEvent.BaseTax?.IsValid == true || retrochargeEvent.ShippingTax?.IsValid == true)
			{
				yield return new NonOrderFee
				{
					Amount = retrochargeEvent.BaseTax?.CurrencyAmount + retrochargeEvent.ShippingTax?.CurrencyAmount,
					PostedDate = retrochargeEvent.PostedDate,
					CurrencyCode = retrochargeEvent.BaseTax?.CurrencyCode ?? retrochargeEvent.ShippingTax?.CurrencyCode,
				};
			}
		}
	}
}
