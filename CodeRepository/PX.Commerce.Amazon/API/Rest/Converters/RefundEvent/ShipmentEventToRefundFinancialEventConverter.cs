#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="ShipmentEvent"/> to the <see cref="OrderFinancialEvent"/>.
/// </summary>
public class ShipmentEventToRefundFinancialEventConverter : IConverter<ShipmentEvent, IEnumerable<RefundFinancialEvent>>
{
	private readonly IConverter<ShipmentItem, IEnumerable<RefundFinancialEvent>> shipmentItemConverter;

	/// <summary>
	/// Initializes a new instance of the <see cref="ShipmentEventToRefundFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="shipmentItemConverter">The shipment item converter.</param>
	public ShipmentEventToRefundFinancialEventConverter(IConverter<ShipmentItem, IEnumerable<RefundFinancialEvent>> shipmentItemConverter) => 
		this.shipmentItemConverter = shipmentItemConverter;

	/// <summary>
	/// Converts the <see cref="ShipmentEvent"/> to the <see cref="OrderFinancialEvent"/>.
	/// </summary>
	/// <param name="shipmentEvent">The shipment event to convert.</param>
	/// <returns>The sequence of refund financial events related to the shipment event.</returns>
	public IEnumerable<RefundFinancialEvent> Convert(ShipmentEvent shipmentEvent)
	{
		if (shipmentEvent is null
			|| shipmentEvent.ShipmentItemAdjustmentList == null)
			yield break;

		foreach (ShipmentItem shipmentItem in shipmentEvent.ShipmentItemAdjustmentList)
		{
			foreach (RefundFinancialEvent orderFinancialEvent in this.shipmentItemConverter.Convert(shipmentItem))
			{
				orderFinancialEvent.AmazonOrderId = shipmentEvent.AmazonOrderId;
				orderFinancialEvent.MarketplaceName = shipmentEvent.MarketplaceName;
				orderFinancialEvent.PostedDate = shipmentEvent.PostedDate;

				yield return orderFinancialEvent;
			}
		}
	}
}
