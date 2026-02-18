#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a functionality to convert the <see cref="ShipmentEvent"/> to the <see cref="OrderFinancialEvent"/>.
/// </summary>
public class ShipmentEventToOrderFinancialEventConverter : IConverter<ShipmentEvent, IEnumerable<OrderFinancialEvent>>
{
	private readonly IConverter<ShipmentItem, IEnumerable<OrderFinancialEvent>> shipmentItemConverter;

	/// <summary>
	/// Initializes a new instance of the <see cref="ShipmentEventToOrderFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="shipmentItemConverter">The shipment item converter.</param>
	public ShipmentEventToOrderFinancialEventConverter(IConverter<ShipmentItem, IEnumerable<OrderFinancialEvent>> shipmentItemConverter) => 
		this.shipmentItemConverter = shipmentItemConverter;

	/// <summary>
	/// Converts the <see cref="ShipmentEvent"/> to the <see cref="OrderFinancialEvent"/>.
	/// </summary>
	/// <param name="shipmentEvent">The shipment event to convert.</param>
	/// <returns>The sequence of order financial events related to the shipment event.</returns>
	public IEnumerable<OrderFinancialEvent> Convert(ShipmentEvent shipmentEvent)
	{
		if (shipmentEvent is null
			|| shipmentEvent.ShipmentItemList == null)
			yield break;

		foreach (ShipmentItem shipmentItem in shipmentEvent.ShipmentItemList)
		{
			foreach (OrderFinancialEvent orderFinancialEvent in this.shipmentItemConverter.Convert(shipmentItem))
			{
				orderFinancialEvent.AmazonOrderId = shipmentEvent.AmazonOrderId;
				orderFinancialEvent.MarketplaceName = shipmentEvent.MarketplaceName;
				orderFinancialEvent.PostedDate = shipmentEvent.PostedDate;

				yield return orderFinancialEvent;
			}
		}
	}
}
