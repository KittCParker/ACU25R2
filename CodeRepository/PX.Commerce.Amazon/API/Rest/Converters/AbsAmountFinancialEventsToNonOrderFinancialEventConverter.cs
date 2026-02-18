#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides functionality to convert Amazon financial events to commerce non-order related financial events.
/// </summary>
public class AbsAmountFinancialEventsToNonOrderFinancialEventConverter : FinancialEventsToNonOrderFinancialEventConverter, IAbsAmountFinancialEventsToNonOrderFinancialEventConverter
{
	/// <inheritdoc/>
	protected override void UpdateConverted(IExternEntity financialEvent, NonOrderFee nonOrderFee)
	{
		base.UpdateConverted(financialEvent, nonOrderFee);
		nonOrderFee.Amount = Math.Abs(nonOrderFee.Amount!.Value);
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="AbsAmountFinancialEventsToNonOrderFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="feeConverter">The fee component converter.</param>
	/// <param name="chargeConverter">The charge component converter.</param>
	/// <param name="shipmentItemConverter">The shipment item converter.</param>
	public AbsAmountFinancialEventsToNonOrderFinancialEventConverter(IConverter<FeeComponent, NonOrderFee> feeConverter,
		IConverter<ChargeComponent, NonOrderFee> chargeConverter,
		IConverter<ShipmentItem, IEnumerable<NonOrderFee>> shipmentItemConverter)
		: base(feeConverter, chargeConverter, shipmentItemConverter)
	{
	}
}
