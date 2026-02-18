#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="ShipmentItem"/> to the <see cref="NonOrderFee"/>.
/// </summary>
public class ShipmentItemToNonOrderFeeConverter : IConverter<ShipmentItem, IEnumerable<NonOrderFee>>
{
	private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

	private readonly IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter;

	private readonly IConverter<Promotion, NonOrderFee> promotionConverter;

	/// <summary>
	/// Initializes a new instance of the <see cref="ShipmentItemToNonOrderFeeConverter"/> class.
	/// </summary>
	/// <param name="feeComponentConverter">The fee component converter.</param>
	/// <param name="chargeComponentConverter">The charge component converter.</param>
	/// <param name="promotionConverter">The promotion converter.</param>
	public ShipmentItemToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter,
		IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter,
		IConverter<Promotion, NonOrderFee> promotionConverter)
	{
		this.feeComponentConverter = feeComponentConverter;
		this.chargeComponentConverter = chargeComponentConverter;
		this.promotionConverter = promotionConverter;
	}

	/// <summary>
	/// Converts the <see cref="ShipmentItem"/> to the <see cref="NonOrderFee"/>.
	/// </summary>
	/// <param name="shipmentItem">The shipment event to convert.</param>
	/// <returns>The sequence of order financial events related to the shipment item.</returns>
	public IEnumerable<NonOrderFee> Convert(ShipmentItem shipmentItem)
	{
		if (shipmentItem is null)
			yield break;

		foreach (ChargeComponent chargeComponent in shipmentItem.ItemChargeAdjustmentList ?? [])
		{
			if (!chargeComponent.IsValid)
				continue;

			yield return chargeComponentConverter.Convert(chargeComponent);
		}

		foreach (FeeComponent feeComponent in shipmentItem.ItemFeeAdjustmentList ?? [])
		{
			if (!feeComponent.IsValid)
				continue;

			yield return feeComponentConverter.Convert(feeComponent);
		}

		foreach (TaxWithheldComponent taxWithheldComponent in shipmentItem.ItemTaxWithheldList ?? [])
		{
			if (!taxWithheldComponent.IsValid)
				continue;

			foreach (ChargeComponent chargeComponent in taxWithheldComponent.TaxesWithheld)
			{
				if (!chargeComponent.IsValid)
					continue;

				yield return chargeComponentConverter.Convert(chargeComponent);
			}
		}

		foreach (ChargeComponent chargeComponent in shipmentItem.ItemChargeList ?? [])
		{
			if (!chargeComponent.IsValid)
				continue;

			yield return chargeComponentConverter.Convert(chargeComponent);
		}

		foreach (FeeComponent feeComponent in shipmentItem.ItemFeeList ?? [])
		{
			if (!feeComponent.IsValid)
				continue;

			yield return feeComponentConverter.Convert(feeComponent);
		}

		foreach (Promotion promotion in shipmentItem.PromotionList ?? [])
		{
			if (!promotion.IsValid)
				continue;

			yield return promotionConverter.Convert(promotion);
		}

		foreach (Promotion promotion in shipmentItem.PromotionAdjustmentList ?? [])
		{
			if (!promotion.IsValid)
				continue;

			yield return promotionConverter.Convert(promotion);
		}
	}
}
