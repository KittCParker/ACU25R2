#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides functionality to convert Amazon financial events to commerce refund related financial events.
/// </summary>
public class FinancialEventsToRefundFinancialEventConverter : FinancialEventsConverterBase<OrderFinancialEvents, RefundFinancialEvent>, IFinancialEventsToRefundFinancialEventConverter
{
	/// <summary>
	/// Initializes a new instance of the <see cref="FinancialEventsToRefundFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="shipmentEventConverter">The shipment event converter.</param>
	public FinancialEventsToRefundFinancialEventConverter(IConverter<ShipmentEvent, IEnumerable<RefundFinancialEvent>> shipmentEventConverter)
	{
		this.Converters = new() { { typeof(ShipmentEvent), (entity) => shipmentEventConverter.Convert(entity as ShipmentEvent) } };
		this.TargetProperties = [nameof(OrderFinancialEvents.RefundEventList)];
	}
}
