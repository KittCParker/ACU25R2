#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="ShipmentItem"/> to the <see cref="OrderFinancialEvent"/>.
/// </summary>
public class ShipmentItemToOrderFinancialEventConverter : IConverter<ShipmentItem, IEnumerable<OrderFinancialEvent>>
{
	/// <summary>
	/// Converts the <see cref="ShipmentItem"/> to the <see cref="OrderFinancialEvent"/>.
	/// </summary>
	/// <param name="shipmentItem">The shipment event to convert.</param>
	/// <returns>The sequence of order financial events related to the shipment item.</returns>
	public IEnumerable<OrderFinancialEvent> Convert(ShipmentItem shipmentItem)
	{
		if (shipmentItem is null)
			yield break;

		foreach (TaxWithheldComponent taxWithheldComponent in shipmentItem.ItemTaxWithheldList ?? [])
		{
			if (!taxWithheldComponent.IsValid)
				continue;

			foreach (ChargeComponent chargeComponent in taxWithheldComponent.TaxesWithheld)
			{
				if (!chargeComponent.IsValid)
					continue;

				yield return new OrderFinancialEvent
				{
					CurrencyCode = chargeComponent.ChargeAmount.CurrencyCode,
					TaxWithheld = chargeComponent.ChargeAmount.CurrencyAmount
				};
			}
		}

		foreach (ChargeComponent chargeComponent in shipmentItem.ItemChargeList ?? [])
		{
			if (!chargeComponent.IsValid)
				continue;

			yield return new OrderFinancialEvent
			{
				CurrencyCode = chargeComponent.ChargeAmount.CurrencyCode,
				ItemCharge = chargeComponent.ChargeAmount.CurrencyAmount
			};
		}

		foreach (FeeComponent feeComponent in shipmentItem.ItemFeeList ?? [])
		{
			if (!feeComponent.IsValid)
				continue;

			yield return new OrderFinancialEvent
			{
				CurrencyCode = feeComponent.FeeAmount.CurrencyCode,
				ItemFee = feeComponent.FeeAmount.CurrencyAmount
			};
		}

		foreach (Promotion promotion in shipmentItem.PromotionList ?? [])
		{
			if (!promotion.IsValid)
				continue;

			yield return new OrderFinancialEvent
			{
				CurrencyCode = promotion.PromotionAmount.CurrencyCode,
				Promotions = promotion.PromotionAmount.CurrencyAmount
			};
		}
	}
}
