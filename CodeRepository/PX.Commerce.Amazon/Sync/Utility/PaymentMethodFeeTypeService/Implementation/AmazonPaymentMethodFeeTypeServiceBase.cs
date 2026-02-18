#nullable enable
using PX.Commerce.Amazon.Amazon.DAC;
using PX.Commerce.Objects;
using PX.Commerce.Objects.BC.Descriptor.Slots;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <inheritdoc/>
public abstract class AmazonPaymentMethodFeeTypeServiceBase : PaymentMethodFeeTypeServiceBase
{
	/// <inheritdoc/>
	protected override string FeeMappingIsAbsentMessage => AmazonMessages.FeeMappingIsAbsent;

	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonPaymentMethodFeeTypeServiceBase"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	protected AmazonPaymentMethodFeeTypeServiceBase(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}

	/// <inheritdoc/>
	protected override void InitializeCustomFields(BCFeeMapping feeMapping, string feeTypeDescription)
	{
		feeMapping.FeeType = FeeType;
		feeMapping.GetExtension<BCFeeMappingExtAmazon>().FeeDescription = feeTypeDescription;
	}

	/// <inheritdoc/>
	protected override string GetDescriptionTypeIdentifier(BCFeeMapping feeMapping) => feeMapping.GetExtension<BCFeeMappingExtAmazon>().FeeDescription;

	///<inheritdoc/>
	protected override bool TryGetCachedFeeMapping(FeeMappingCacheKey feeMappingCacheKey, out BCFeeMapping? feeMapping)
	{
		feeMapping = null;

		AmazonBCFeeMappingSlotFilter bCFeeMappingSlotFilter = new()
		{
			BindingId = BindingId,
			Cache = Cache,
			FeeType = FeeType,
			FeeDescription = feeMappingCacheKey.EventFeeDescription,
			PaymentMethodMappingId = feeMappingCacheKey.PaymentMethodMappingId
		};

		if (!AmazonFeeMappingSlot.TryGetValue(bCFeeMappingSlotFilter, out BCFeeMapping? cachedFeeMapping))
			return false;

		feeMapping = cachedFeeMapping;

		return true;
	}

	/// <inheritdoc/>
	protected override void HandleNotLinkedFeeMappings(IEnumerable<string> notLinkedFeeTypes, BCPaymentMethods paymentMethod) =>
		throw new PXException(AmazonMessages.FeesNotLinkedToEntryType, paymentMethod.StorePaymentMethod, string.Join(", ", notLinkedFeeTypes));
}
