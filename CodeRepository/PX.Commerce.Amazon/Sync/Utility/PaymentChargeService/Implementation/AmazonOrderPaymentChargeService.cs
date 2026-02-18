#nullable enable
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Objects.Common.Extensions;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to populate payment with fee charges.
/// </summary>
public class AmazonOrderPaymentChargeService : PaymentChargeServiceBase<ChargeServiceParameters<IEnumerable<ShipmentEvent>>, IEnumerable<ShipmentEvent>>, IAmazonOrderPaymentChargeService
{
	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonOrderPaymentChargeService"/>.
	/// </summary>
	/// <param name="logger">The logger.</param>
	/// <param name="paymentMethodFeeTypeService">The payment method fee type service.</param>
	public AmazonOrderPaymentChargeService(ILogger logger, IPaymentMethodFeeTypeService paymentMethodFeeTypeService)
		: base(logger, paymentMethodFeeTypeService)
	{
	}

	/// <summary>
	/// Gets the order fee charge components.
	/// </summary>
	/// <param name="orderEvents">The financial events that store the order fee charges.</param>
	/// <returns>The refund fee charges.</returns>
	protected override IEnumerable<ICharge> GetChargeComponents(IEnumerable<ShipmentEvent> orderEvents)
	{
		if (orderEvents.IsEmpty())
			return [];

		IEnumerable<ShipmentItem> orderShipmentItems = orderEvents
			.Where(refundEvent => refundEvent.ShipmentItemList != null)
			.SelectMany(refundEvent => refundEvent.ShipmentItemList);

		IEnumerable<ICharge> orderItemFeeComponents = orderShipmentItems
			.Where(orderShipmentItem => orderShipmentItem.ItemFeeList != null)
			.SelectMany(orderShipmentItem => orderShipmentItem.ItemFeeList);
		IEnumerable<ICharge> orderTaxWithheldComponents = orderShipmentItems
			.Where(orderShipmentItem => orderShipmentItem.ItemTaxWithheldList != null)
			.SelectMany(orderShipmentItem => orderShipmentItem.ItemTaxWithheldList)
			.Where(taxWithheldComponent => taxWithheldComponent.TaxesWithheld != null)
			.SelectMany(taxWithheldComponent => taxWithheldComponent.TaxesWithheld);

		IEnumerable<ICharge> feeCharges = orderItemFeeComponents
			.Concat(orderTaxWithheldComponents);

		return feeCharges;
	}

	/// <inheritdoc/>
	protected override decimal AdjustAmountSign(decimal feeAmount) => Math.Abs(feeAmount);
}
