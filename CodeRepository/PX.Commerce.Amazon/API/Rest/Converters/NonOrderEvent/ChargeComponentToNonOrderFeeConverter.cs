using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ChargeComponentToNonOrderFeeConverter : IConverter<ChargeComponent, NonOrderFee>
	{
		public NonOrderFee Convert(ChargeComponent chargeComponent)
		{
			if (chargeComponent is null)
				throw new PXArgumentException(nameof(chargeComponent), ErrorMessages.ArgumentNullException);

			if (!chargeComponent.IsValid)
				throw new PXArgumentException(nameof(chargeComponent), ErrorMessages.FieldIsEmpty, nameof(chargeComponent));

			return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(chargeComponent.ChargeAmount.CurrencyAmount),
				FeeDescription = chargeComponent.ChargeType,
				CurrencyCode = chargeComponent.ChargeAmount.CurrencyCode,
			};
		}
	}
}
