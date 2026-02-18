#nullable enable
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects.Model;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects;

/// <summary>
/// Provides the functionality to populate a payment with charges.
/// </summary>
public abstract class PaymentChargeServiceBase<TParameter, TExternal> : IPaymentChargeService<TParameter, TExternal>
	where TParameter : ChargeServiceParameters<TExternal>
{
	private ILogger Logger { get; }

	private IPaymentMethodFeeTypeService PaymentMethodFeeTypeService { get; }

	/// <summary>
	/// Initializes a new instance of the <see cref="PaymentChargeServiceBase{TParameter, TExternal}"/>.
	/// </summary>
	/// <param name="logger">The logger.</param>
	/// <param name="paymentMethodFeeTypeService">The payment method fee type service.</param>
	protected PaymentChargeServiceBase(ILogger logger, IPaymentMethodFeeTypeService paymentMethodFeeTypeService)
	{
		if (logger is null)
			throw new ArgumentNullException(nameof(logger));

		if (paymentMethodFeeTypeService is null)
			throw new ArgumentNullException(nameof(paymentMethodFeeTypeService));

		Logger = logger;
		PaymentMethodFeeTypeService = paymentMethodFeeTypeService;
	}

	private void AddMissedFeeTypes(TExternal externalCharges, BCPaymentMethods paymentMethod)
	{
		if (externalCharges is null)
			return;

		IEnumerable<string> feeTypes = GetChargeComponents(externalCharges)
			.Select(charge => charge.ChargeDescription);

		PaymentMethodFeeTypeService.AddMissedFeeTypes(feeTypes, paymentMethod);
	}

	private void CreatePaymentChargesForFees(IEnumerable<FeeCharge> feeCharges, IPaymentChargeHolder payment)
	{
		var feeChargesByEntryType = feeCharges.GroupBy(refundFee => refundFee.EntryTypeID);

		payment.Charges = [];

		foreach (var feeChargeByEntryType in feeChargesByEntryType)
		{
			decimal feeTotalAmountByEntryType = feeChargeByEntryType.Sum(feeCharge => feeCharge.Amount);

			if (feeTotalAmountByEntryType == decimal.Zero)
				continue;

			PaymentCharge paymentCharge = new()
			{
				EntryTypeID = feeChargeByEntryType.Key.ValueField(),
				Amount = AdjustAmountSign(feeTotalAmountByEntryType).ValueField()
			};

			payment.Charges.Add(paymentCharge);
		}
	}

	/// <summary>
	/// Adjusts the fee amount sign according to the the source of the fee.
	/// </summary>
	/// <param name="feeAmount">The fee amount.</param>
	/// <returns>The updated fee amount to match the refund or payment logic.</returns>
	protected abstract decimal AdjustAmountSign(decimal feeAmount);

	/// <summary>
	/// Gets the charges from the specified <paramref name="externalCharges"/> container.
	/// </summary>
	/// <param name="externalCharges">The external charges container.</param>
	/// <returns>The collection of charges.</returns>
	protected abstract IEnumerable<ICharge> GetChargeComponents(TExternal externalCharges);

	/// <summary>
	/// Gets the fee charges from the specified <paramref name="feeContainer"/>.
	/// </summary>
	/// <param name="feeContainer">The external fees container.</param>
	/// <param name="paymentMethod">The payment method the fee types belong to.</param>
	/// <returns>The fee charges.</returns>
	private IEnumerable<FeeCharge> GetFeeCharges(TExternal feeContainer, BCPaymentMethods paymentMethod)
	{
		if (feeContainer is null)
			return [];

		IEnumerable<FeeCharge> feeCharges = GetChargeComponents(feeContainer)
			.Where(charge => charge.ChargedAmount != decimal.Zero)
			.Where(charge => !string.IsNullOrWhiteSpace(charge.ChargeDescription))
			.Select(ToFeeCharge);

		return feeCharges;

		FeeCharge ToFeeCharge(ICharge charge)
		{
			(string entryTypeID, bool isFeeMappingActive) = this.GetFeeTypeSelector(charge.ChargeDescription, paymentMethod);

			return new FeeCharge()
			{
				Amount = charge.ChargedAmount,
				FeeDescription = charge.ChargeDescription,
				EntryTypeID = entryTypeID,
				IsFeeTypeActive = isFeeMappingActive
			};
		}
	}

	/// <summary>
	/// Gets a function that selects a fee type data by the specified <paramref name="feeDescription"/> and <paramref name="paymentMethod"/>.
	/// </summary>
	/// <param name="feeDescription">The fee description that defines the fee type.</param>
	/// <param name="paymentMethod">The payment method the fee type belongs to.</param>
	/// <returns>A function fee type data selector.</returns>
	protected (string EntryTypeID, bool IsFeeMappingActive) GetFeeTypeSelector(string feeDescription, BCPaymentMethods paymentMethod)
	{
		BCFeeMapping feeMapping = PaymentMethodFeeTypeService!.GetStoredFeeMapping(feeDescription, paymentMethod);

		return (feeMapping.EntryTypeID, feeMapping.Active!.Value);
	}

	/// <inheritdoc/>
	public void PopulatePaymentCharges(TParameter parameter)
	{
		if (parameter is null || !parameter.IsValid)
			throw new ArgumentNullException(nameof(parameter));

		AddMissedFeeTypes(parameter.FeeChargeContainer, parameter.PaymentMethodMapping);

		IEnumerable<FeeCharge> feeCharges = GetFeeCharges(parameter.FeeChargeContainer, parameter.PaymentMethodMapping);

		List<FeeCharge> activeFeeCharges = [];
		foreach (FeeCharge feeCharge in feeCharges)
		{
			if (!feeCharge.IsFeeTypeActive)
			{
				Logger.LogCommerceWarning(BCLogScopeFactory.ForType(GetType()), BCObjectsMessages.FeeMappingIsInactive, feeCharge.FeeDescription!, feeCharge.Amount);
				continue;
			}
			activeFeeCharges.Add(feeCharge);
		}

		CreatePaymentChargesForFees(activeFeeCharges, parameter.PaymentHolder);
	}
}
