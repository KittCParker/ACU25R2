#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters;

public class RemovalShipmentEventToNonOrderFeeConverter : IConverter<RemovalShipmentEvent, IEnumerable<NonOrderFee>>
{
	public IEnumerable<NonOrderFee> Convert(RemovalShipmentEvent removalShipmentEvent)
	{
		if (removalShipmentEvent is null)
			throw new PXArgumentException(nameof(removalShipmentEvent), ErrorMessages.ArgumentNullException);

		if (!removalShipmentEvent.IsValid)
			yield break;

		decimal feeAmount = decimal.Zero;
		decimal revenueAmount = decimal.Zero;
		decimal taxAmount = decimal.Zero;
		decimal taxWithheldAmount = decimal.Zero;
		foreach (var item in removalShipmentEvent.RemovalShipmentItemList)
		{
			feeAmount += System.Convert.ToDecimal(item.FeeAmount?.CurrencyAmount);
			revenueAmount += System.Convert.ToDecimal(item.Revenue.CurrencyAmount);
			taxAmount += System.Convert.ToDecimal(item.TaxAmount?.CurrencyAmount);
			taxWithheldAmount += System.Convert.ToDecimal(item.TaxWithheld?.CurrencyAmount);
		}

		yield return new NonOrderFee
		{
			Amount = feeAmount + revenueAmount + taxAmount + taxWithheldAmount,
			FeeDescription = removalShipmentEvent.TransactionType.ToString(),
			PostedDate = removalShipmentEvent.PostedDate,
			CurrencyCode = removalShipmentEvent.RemovalShipmentItemList.First().Revenue.CurrencyCode
		};
	}
}
