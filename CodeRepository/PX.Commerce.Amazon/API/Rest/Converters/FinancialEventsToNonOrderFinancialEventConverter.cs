#nullable enable
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides functionality to convert Amazon financial events to commerce non-order related financial events.
/// </summary>
public class FinancialEventsToNonOrderFinancialEventConverter : FinancialEventsConverterBase<NonOrderFinancialEvents, NonOrderFee>, IFinancialEventsToNonOrderFinancialEventConverter
{
	/// <inheritdoc/>
	protected override void UpdateConverted(IExternEntity financialEvent, NonOrderFee nonOrderFee)
	{
		nonOrderFee.FeeDescription = $"{financialEvent.GetType().Name} - {nonOrderFee.FeeDescription}";
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="FinancialEventsToNonOrderFinancialEventConverter"/> class.
	/// </summary>
	/// <param name="feeConverter">The fee component converter.</param>
	/// <param name="chargeConverter">The charge component converter.</param>
	/// <param name="shipmentItemConverter">The shipment item converter.</param>
	public FinancialEventsToNonOrderFinancialEventConverter(IConverter<FeeComponent, NonOrderFee> feeConverter,
		IConverter<ChargeComponent, NonOrderFee> chargeConverter,
		IConverter<ShipmentItem, IEnumerable<NonOrderFee>> shipmentItemConverter)
	{
		this.Converters = new Dictionary<Type, Func<IExternEntity, IEnumerable<NonOrderFee>>>
		{
			{ typeof(ShipmentEvent), (entity) => new ShipmentEventToNonOrderFeeConverter(feeConverter, shipmentItemConverter).Convert(entity as ShipmentEvent) },
			{ typeof(AdhocDisbursementEvent), (entity) => new AdhocDisbursementEventToNonOrderFeeConverter().Convert(entity as AdhocDisbursementEvent) },
			{ typeof(AdjustmentEvent), (entity) => new AdjustmentEventToNonOrderFeeConverter().Convert(entity as AdjustmentEvent) },
			{ typeof(AffordabilityExpenseEvent), (entity) => new AffordabilityExpenseEventToNonOrderFeeConverter().Convert(entity as AffordabilityExpenseEvent) },
			{ typeof(CapacityReservationBillingEvent), (entity) => new CapacityReservationBillingEventToNonOrderFeeConverter().Convert(entity as CapacityReservationBillingEvent) },
			{ typeof(ChargeRefundEvent), (entity) => new ChargeRefundEventToNonOrderFeeConverter().Convert(entity as ChargeRefundEvent) },
			{ typeof(CouponPaymentEvent), (entity) => new CouponPaymentEventToNonOrderFeeConverter(feeConverter, chargeConverter).Convert(entity as CouponPaymentEvent) },
			{ typeof(DebtRecoveryEvent), (entity) => new DebtRecoveryEventToNonOrderFeeConverter().Convert(entity as DebtRecoveryEvent) },
			{ typeof(FailedAdhocDisbursementEvent), (entity) => new FailedAdhocDisbursementEventToNonOrderFeeConverter().Convert(entity as FailedAdhocDisbursementEvent) },
			{ typeof(FBALiquidationEvent), (entity) => new FBALiquidationEventToNonOrderFeeConverter().Convert(entity as FBALiquidationEvent) },
			{ typeof(ImagingServicesFeeEvent), (entity) => new ImagingServicesFeeEventToNonOrderFeeConverter(feeConverter).Convert(entity as ImagingServicesFeeEvent) },
			{ typeof(LoanServicingEvent), (entity) => new LoanServicingEventToNonOrderFeeConverter().Convert(entity as LoanServicingEvent) },
			{ typeof(NetworkComminglingTransactionEvent), (entity) => new NetworkComminglingTransactionEventToNonOrderFeeConverter().Convert(entity as NetworkComminglingTransactionEvent) },
			{ typeof(PayWithAmazonEvent), (entity) => new PayWithAmazonEventToNonOrderFeeConverter(feeConverter).Convert(entity as PayWithAmazonEvent) },
			{ typeof(ProductAdsPaymentEvent), (entity) => new ProductAdsPaymentEventToNonOrderFeeConverter().Convert(entity as ProductAdsPaymentEvent) },
			{ typeof(RemovalShipmentAdjustmentEvent), (entity) => new RemovalShipmentAdjustmentEventToNonOrderFeeConverter().Convert(entity as RemovalShipmentAdjustmentEvent) },
			{ typeof(RemovalShipmentEvent), (entity) => new RemovalShipmentEventToNonOrderFeeConverter().Convert(entity as RemovalShipmentEvent) },
			{ typeof(RentalTransactionEvent), (entity) => new RentalTransactionEventToNonOrderFeeConverter(feeConverter, chargeConverter).Convert(entity as RentalTransactionEvent) },
			{ typeof(RetrochargeEvent), (entity) => new RetrochargeEventToNonOrderFeeConverter(chargeConverter).Convert(entity as RetrochargeEvent) },
			{ typeof(SAFETReimbursementEvent), (entity) => new SAFETReimbursementEventToNonOrderFeeConverter().Convert(entity as SAFETReimbursementEvent) },
			{ typeof(SellerDealPaymentEvent), (entity) => new SellerDealPaymentEventToNonOrderFeeConverter().Convert(entity as SellerDealPaymentEvent) },
			{ typeof(SellerReviewEnrollmentPaymentEvent), (entity) => new SellerReviewEnrollmentPaymentEventToNonOrderFeeConverter(feeConverter, chargeConverter).Convert(entity as SellerReviewEnrollmentPaymentEvent) },
			{ typeof(ServiceFeeEvent), (entity) => new ServiceFeeEventToNonOrderFeeConverter(feeConverter).Convert(entity as ServiceFeeEvent) },
			{ typeof(SolutionProviderCreditEvent), (entity) => new SolutionProviderCreditEventToNonOrderFeeConverter().Convert(entity as SolutionProviderCreditEvent) },
			{ typeof(TaxWithholdingEvent), (entity) => new TaxWithholdingEventToNonOrderFeeConverter().Convert(entity as TaxWithholdingEvent) },
			{ typeof(TDSReimbursementEvent), (entity) => new TDSReimbursementEventToNonOrderFeeConverter().Convert(entity as TDSReimbursementEvent) },
			{ typeof(TrialShipmentEvent), (entity) => new TrialShipmentEventToNonOrderFeeConverter(feeConverter).Convert(entity as TrialShipmentEvent) },
			{ typeof(ValueAddedServiceChargeEvent), (entity) => new ValueAddedServiceChargeEventToNonOrderFeeConverter().Convert(entity as ValueAddedServiceChargeEvent) },
		};
	}
}
