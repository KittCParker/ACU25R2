#nullable enable
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Objects.Common.Extensions;
using Serilog;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Provides functionality to populate payment with fee charges.
/// </summary>
public class SPOrderPaymentChargeService : PaymentChargeServiceBase<ChargeServiceParameters<IEnumerable<OrderTransactionFeeGQL>>, IEnumerable<OrderTransactionFeeGQL>>
{
	/// <summary>
	/// Initializes a new instance of the <see cref="SPOrderPaymentChargeService"/>.PaymentMethodFeeTypeServiceBase.cs
	/// </summary>
	/// <param name="logger">The logger.</param>
	/// <param name="paymentMethodFeeTypeService">The payment method fee type service.</param>
	public SPOrderPaymentChargeService(ILogger logger, IPaymentMethodFeeTypeService paymentMethodFeeTypeService)
		: base(logger, paymentMethodFeeTypeService)
	{
	}

	/// <inheritdoc/>
	protected override IEnumerable<ICharge> GetChargeComponents(IEnumerable<OrderTransactionFeeGQL> externalCharges)
	{
		if (externalCharges.IsEmpty())
			return [];

		return externalCharges;
	}

	/// <inheritdoc/>
	protected override decimal AdjustAmountSign(decimal feeAmount) => Math.Abs(feeAmount);
}
