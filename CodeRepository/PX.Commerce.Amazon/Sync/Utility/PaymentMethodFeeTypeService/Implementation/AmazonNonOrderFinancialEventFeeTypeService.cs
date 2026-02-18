#nullable enable
using PX.Commerce.Objects;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to handle amazon non-order-related fee types for non-order financial events.
/// </summary>
public class AmazonNonOrderFinancialEventFeeTypeService : AmazonPaymentMethodNonOrderFeeTypeService, IAmazonNonOrderFinancialEventFeeTypeService
{
	/// <inheritdoc/>
	protected override string FeeMappingIsAbsentMessage => string.Empty;

	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonPaymentMethodNonOrderFeeTypeService"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	public AmazonNonOrderFinancialEventFeeTypeService(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}

	/// <inheritdoc/>
	protected override void HandleNotLinkedFeeMappings(IEnumerable<string> notLinkedFeeTypes, BCPaymentMethods paymentMethod) { }

	/// <inheritdoc/>
	protected override void InitializeCustomFields(BCFeeMapping feeMapping, string feeTypeDescription)
	{
		base.InitializeCustomFields(feeMapping, feeTypeDescription);
		feeMapping.Active = false;
	}
}
