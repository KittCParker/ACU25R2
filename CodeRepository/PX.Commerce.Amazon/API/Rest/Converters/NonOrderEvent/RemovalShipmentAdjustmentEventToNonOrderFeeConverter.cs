using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class RemovalShipmentAdjustmentEventToNonOrderFeeConverter : IConverter<RemovalShipmentAdjustmentEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(RemovalShipmentAdjustmentEvent removalShipmentAdjustmentEvent)
		{
			if (removalShipmentAdjustmentEvent is null)
				throw new PXArgumentException(nameof(removalShipmentAdjustmentEvent), ErrorMessages.ArgumentNullException);

			if (!removalShipmentAdjustmentEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = removalShipmentAdjustmentEvent.RemovalShipmentItemAdjustmentList.Select(shipmentItem => System.Convert.ToDecimal(shipmentItem.RevenueAdjustment.CurrencyAmount)).Sum(),
				FeeDescription = removalShipmentAdjustmentEvent.TransactionType.ToString(),
				PostedDate = removalShipmentAdjustmentEvent.PostedDate,
				CurrencyCode = removalShipmentAdjustmentEvent.RemovalShipmentItemAdjustmentList.First().RevenueAdjustment.CurrencyCode
			};
		}
	}
}
