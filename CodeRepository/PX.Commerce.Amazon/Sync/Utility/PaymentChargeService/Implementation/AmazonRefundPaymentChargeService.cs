#nullable enable
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Objects.Common.Extensions;
using Serilog;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to populate payment with fee charges.
/// </summary>
public class AmazonRefundPaymentChargeService : PaymentChargeServiceBase<ChargeServiceParameters<IEnumerable<ShipmentItem>>, IEnumerable<ShipmentItem>>, IAmazonRefundPaymentChargeService
{
	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonRefundPaymentChargeService"/>.
	/// </summary>
	/// <param name="logger">The logger.</param>
	/// <param name="paymentMethodFeeTypeService">The payment method fee type service.</param>
	public AmazonRefundPaymentChargeService(ILogger logger, IPaymentMethodFeeTypeService paymentMethodFeeTypeService)
		: base(logger, paymentMethodFeeTypeService)
	{
	}

	/// <summary>
	/// Gets the refund fee charges related to <see cref="ShipmentItem.ItemFeeAdjustmentList"/> and <see cref="ShipmentItem.ItemTaxWithheldList"/>.
	/// </summary>
	/// <param name="shipmentItems">The financial events that store the refund fee charges.</param>
	/// <returns>The valid refund fee charges.</returns>
	protected override IEnumerable<ICharge> GetChargeComponents(IEnumerable<ShipmentItem> shipmentItems)
	{
		if (shipmentItems.IsEmpty())
			return [];

		return AmazonRefundPaymentChargeService.GetRefundCharges(shipmentItems);
	}

	/// <summary>
	/// Gets the list of shipment item adjustments from the 
	/// </summary>
	/// <param name="refundEvents">The collection of shipment events.</param>
	/// <returns>The collection of shipment adjustments related to refund payment fees.</returns>
	public static IEnumerable<ShipmentItem> GetRefundShipmentAdjustments(IEnumerable<ShipmentEvent> refundEvents)
	{
		if (refundEvents is null || refundEvents.IsEmpty())
			return [];

		IEnumerable<ShipmentItem> shipmentItemAdjustments = refundEvents
			.Where(refundEvent => refundEvent.ShipmentItemAdjustmentList != null)
			.SelectMany(refundEvent => refundEvent.ShipmentItemAdjustmentList);

		return shipmentItemAdjustments;
	}

	private static IEnumerable<ICharge> GetRefundCharges(IEnumerable<ShipmentItem> refundShipmentAdjustments)
	{
		IEnumerable<ICharge> refundFeeAdjustmentComponents = refundShipmentAdjustments
			.Where(refundShipmentItem => refundShipmentItem.ItemFeeAdjustmentList != null)
			.SelectMany(refundShipmentItem => refundShipmentItem.ItemFeeAdjustmentList);
		IEnumerable<ICharge> refundTaxWithheldComponents = refundShipmentAdjustments
			.Where(refundShipmentItem => refundShipmentItem.ItemTaxWithheldList != null)
			.SelectMany(refundShipmentItem => refundShipmentItem.ItemTaxWithheldList)
			.Where(taxWithheldComponent => taxWithheldComponent.TaxesWithheld != null)
			.SelectMany(taxWithheldComponent => taxWithheldComponent.TaxesWithheld);

		IEnumerable<ICharge> feeCharges = refundFeeAdjustmentComponents
			.Concat(refundTaxWithheldComponents);

		return feeCharges;
	}

	/// <inheritdoc/>
	/// <remarks>The refund payment fees are considered with an opposite sign.</remarks>
	protected override decimal AdjustAmountSign(decimal feeAmount) => feeAmount * -1m;
}
