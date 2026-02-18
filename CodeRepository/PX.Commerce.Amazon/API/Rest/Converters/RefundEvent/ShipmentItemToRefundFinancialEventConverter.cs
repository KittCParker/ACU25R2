#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="ShipmentItem"/> to the <see cref="RefundFinancialEvent"/>.
/// </summary>
public class ShipmentItemToRefundFinancialEventConverter : IConverter<ShipmentItem, IEnumerable<RefundFinancialEvent>>
{
	/// <summary>
	/// Converts the <see cref="ShipmentItem"/> to the <see cref="RefundFinancialEvent"/>.
	/// </summary>
	/// <param name="shipmentItem">The shipment event to convert.</param>
	/// <returns>The sequence of refund financial events related to the shipment item.</returns>
	public IEnumerable<RefundFinancialEvent> Convert(ShipmentItem shipmentItem)
	{
		if (shipmentItem is null)
			yield break;

		foreach (ChargeComponent chargeComponent in shipmentItem.ItemChargeAdjustmentList ?? [])
		{
			if (!chargeComponent.IsValid)
				continue;

			yield return new RefundFinancialEvent
			{
				CurrencyCode = chargeComponent.ChargeAmount.CurrencyCode,
				ItemChargeAdjustment = chargeComponent.ChargeAmount.CurrencyAmount
			};
		}

		foreach (FeeComponent feeComponent in shipmentItem.ItemFeeAdjustmentList ?? [])
		{
			if (!feeComponent.IsValid)
				continue;

			yield return new RefundFinancialEvent
			{
				CurrencyCode = feeComponent.FeeAmount.CurrencyCode,
				ItemFeeAdjustment = feeComponent.FeeAmount.CurrencyAmount
			};
		}

		foreach (TaxWithheldComponent taxWithheldComponent in shipmentItem.ItemTaxWithheldList ?? [])
		{
			if (!taxWithheldComponent.IsValid)
				continue;

			foreach (ChargeComponent chargeComponent in taxWithheldComponent.TaxesWithheld)
			{
				if (!chargeComponent.IsValid)
					continue;

				yield return new RefundFinancialEvent
				{
					CurrencyCode = chargeComponent.ChargeAmount.CurrencyCode,
					ItemTaxWithheld = chargeComponent.ChargeAmount.CurrencyAmount
				};
			}
		}

		foreach (Promotion promotion in shipmentItem.PromotionAdjustmentList ?? [])
		{
			if (!promotion.IsValid)
				continue;

			yield return new RefundFinancialEvent
			{
				CurrencyCode = promotion.PromotionAmount.CurrencyCode,
				PromotionalAdjustment = promotion.PromotionAmount.CurrencyAmount
			};
		}
	}
}
