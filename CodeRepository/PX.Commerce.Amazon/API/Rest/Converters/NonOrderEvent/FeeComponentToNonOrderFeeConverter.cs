using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class FeeComponentToNonOrderFeeConverter : IConverter<FeeComponent, NonOrderFee>
	{
		public NonOrderFee Convert(FeeComponent feeComponent)
		{
			if (feeComponent is null)
				throw new PXArgumentException(nameof(feeComponent), ErrorMessages.ArgumentNullException);

			if (!feeComponent.IsValid)
				throw new PXArgumentException(nameof(feeComponent), ErrorMessages.FieldIsEmpty, nameof(feeComponent));

			return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(feeComponent.FeeAmount.CurrencyAmount),
				FeeDescription = feeComponent.FeeType,
				CurrencyCode = feeComponent.FeeAmount.CurrencyCode
			};
		}
	}
}
