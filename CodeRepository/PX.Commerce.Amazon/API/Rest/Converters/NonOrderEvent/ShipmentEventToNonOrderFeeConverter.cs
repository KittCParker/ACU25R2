#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters;

public class ShipmentEventToNonOrderFeeConverter : IConverter<ShipmentEvent, IEnumerable<NonOrderFee>>
{
	private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

	private readonly IConverter<ShipmentItem, IEnumerable<NonOrderFee>> shipmentItemConverter;

	public ShipmentEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter, IConverter<ShipmentItem, IEnumerable<NonOrderFee>> shipmentItemConverter)
	{
		this.feeComponentConverter = feeComponentConverter;
		this.shipmentItemConverter = shipmentItemConverter;
	}

	public IEnumerable<NonOrderFee> Convert(ShipmentEvent shipmentEvent)
	{
		if (shipmentEvent is null)
			yield break;

		if (shipmentEvent.OrderFeeAdjustmentList != null)
		{
			foreach (FeeComponent feeComponent in shipmentEvent.OrderFeeAdjustmentList.Where(feeComponent => feeComponent.IsValid))
				yield return ConvertFeeComponent(feeComponent, shipmentEvent);
		}

		if (shipmentEvent.OrderFeeList != null)
		{
			foreach (FeeComponent feeComponent in shipmentEvent.OrderFeeList.Where(feeComponent => feeComponent.IsValid))
				yield return ConvertFeeComponent(feeComponent, shipmentEvent);
		}

		if (shipmentEvent.ShipmentFeeAdjustmentList != null)
		{
			foreach (FeeComponent feeComponent in shipmentEvent.ShipmentFeeAdjustmentList.Where(feeComponent => feeComponent.IsValid))
				yield return ConvertFeeComponent(feeComponent, shipmentEvent);
		}

		if (shipmentEvent.ShipmentFeeList != null)
		{
			foreach (FeeComponent feeComponent in shipmentEvent.ShipmentFeeList.Where(feeComponent => feeComponent.IsValid))
				yield return ConvertFeeComponent(feeComponent, shipmentEvent);
		}

		foreach (ShipmentItem shipmentItem in shipmentEvent.ShipmentItemAdjustmentList ?? [])
		{
			foreach (NonOrderFee nonOrderFee in this.shipmentItemConverter.Convert(shipmentItem))
			{
				InitializeFields(nonOrderFee, shipmentEvent);
				yield return nonOrderFee;
			}
		}
	}

	private NonOrderFee ConvertFeeComponent(FeeComponent feeComponent, ShipmentEvent shipmentEvent)
	{
		NonOrderFee nonOrderFee = this.feeComponentConverter.Convert(feeComponent);
		InitializeFields(nonOrderFee, shipmentEvent);

		return nonOrderFee;
	}

	private void InitializeFields(NonOrderFee nonOrderFee, ShipmentEvent shipmentEvent)
	{
		nonOrderFee.PostedDate = shipmentEvent.PostedDate;
		nonOrderFee.AmazonOrderId = shipmentEvent.AmazonOrderId;
	}
}
