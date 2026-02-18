#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides functionality to convert Amazon financial events to commerce order related financial events.
/// </summary>
public class FinancialEventsToOrderFinancialEventConverter : FinancialEventsConverterBase<OrderFinancialEvents, OrderFinancialEvent>, IFinancialEventsToOrderFinancialEventConverter
{
	/// <summary>
	/// Initializes a new instance of the <see cref="FinancialEventsToOrderFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="shipmentEventConverter">The shipment event converter.</param>
	public FinancialEventsToOrderFinancialEventConverter(IConverter<ShipmentEvent, IEnumerable<OrderFinancialEvent>> shipmentEventConverter)
	{
		this.Converters = new() { { typeof(ShipmentEvent), (entity) => shipmentEventConverter.Convert(entity as ShipmentEvent) } };
		this.TargetProperties = [nameof(OrderFinancialEvents.ShipmentEventList)];
	}
}
