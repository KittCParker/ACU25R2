#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="Promotion"/> to the <see cref="NonOrderFee"/>.
/// </summary>
public class PromotionToNonOrderFeeConverter : IConverter<Promotion, NonOrderFee>
{
	/// <summary>
	/// Converts the <see cref="Promotion"/> to the <see cref="NonOrderFee"/>.
	/// </summary>
	/// <returns>The sequence of order financial events related to the promotion.</returns>
	public NonOrderFee Convert(Promotion promotion)
	{
		if (promotion is null)
			throw new PXArgumentException(nameof(promotion), ErrorMessages.ArgumentNullException);

		if (!promotion.IsValid)
			throw new PXArgumentException(nameof(promotion), ErrorMessages.FieldIsEmpty, nameof(promotion));

		return new NonOrderFee
		{
			Amount = System.Convert.ToDecimal(promotion.PromotionAmount.CurrencyAmount),
			FeeDescription = promotion.PromotionType,
			CurrencyCode = promotion.PromotionAmount.CurrencyCode,
		};
	}
}
