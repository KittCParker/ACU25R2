#nullable enable
using PX.Commerce.Objects;
using PX.Commerce.Objects.BC.Descriptor.Slots;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Provides functionality to handle shopify fee types.
/// </summary>
public class SPPaymentMethodOrderFeeTypeService : PaymentMethodFeeTypeServiceBase
{
	///<inheritdoc/>
	protected override string FeeType => string.Empty;

	/// <summary>
	/// Initializes a new instance of the <see cref="SPPaymentMethodOrderFeeTypeService"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The bcFeeMappingGraphCache that stores the <see cref="BCFeeMapping"/> cache.</param>
	public SPPaymentMethodOrderFeeTypeService(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}

	///<inheritdoc/>
	protected override string FeeMappingIsAbsentMessage => ShopifyMessages.FeeMappingIsAbsent;

	///<inheritdoc/>
	protected override string GetDescriptionTypeIdentifier(BCFeeMapping feeMapping) => feeMapping.FeeType;

	///<inheritdoc/>
	protected override bool TryGetCachedFeeMapping(FeeMappingCacheKey feeMappingCacheKey, out BCFeeMapping? feeMapping)
	{
		feeMapping = null;

		BCFeeMappingSlotFilter bCFeeMappingSlotFilter = new()
		{
			BindingId = BindingId,
			Cache = Cache,
			FeeType = feeMappingCacheKey.EventFeeDescription,
			PaymentMethodMappingId = feeMappingCacheKey.PaymentMethodMappingId
		};

		if (!BCFeeMappingSlot.TryGetValue(bCFeeMappingSlotFilter, out BCFeeMapping? cachedFeeMapping))
			return false;

		feeMapping = cachedFeeMapping;

		return true;
	}

	///<inheritdoc/>
	protected override void HandleNotLinkedFeeMappings(IEnumerable<string> notLinkedFeeTypes, BCPaymentMethods paymentMethod) =>
		throw new PXException(ShopifyMessages.PaymentFailedFeesNotLinkedToEntryType, paymentMethod.StorePaymentMethod, paymentMethod.PaymentMethodID, string.Join(", ", notLinkedFeeTypes));

	/// <inheritdoc/>
	protected override void InitializeCustomFields(BCFeeMapping feeMapping, string feeTypeDescription)
	{
		feeMapping.FeeType = feeTypeDescription;
	}
}
