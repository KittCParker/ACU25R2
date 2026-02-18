#nullable enable
using PX.Commerce.Amazon.Amazon.DAC;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects.BC.Descriptor.Slots;

/// <summary>
/// Provides a functionality to load and cache <see cref="BCFeeMapping"/> records by the specified filter <see cref="BCFeeMappingSlotFilter"/>.
/// </summary>
public class AmazonFeeMappingSlot : IPrefetchable<AmazonBCFeeMappingSlotFilter>
{
	private Dictionary<AmazonFeeMappingCacheKey, BCFeeMapping> Fees { get; } = [];

	/// <summary>
	/// Gets the <see cref="BCFeeMapping"/> record by the specified <paramref name="filter"/>.
	/// </summary>
	/// <param name="filter">The filter to get the specific <see cref="BCFeeMapping"/>.</param>
	/// <param name="feeMapping">The found cached record of the <see cref="BCFeeMapping"/>.</param>
	/// <returns>True, if the cache contains the matched to the filter value; otherwise - false.</returns>
	public static bool TryGetValue(AmazonBCFeeMappingSlotFilter filter, out BCFeeMapping? feeMapping)
	{
		feeMapping = null;
		AmazonFeeMappingSlot slot = PXDatabase.GetSlot<AmazonFeeMappingSlot, AmazonBCFeeMappingSlotFilter>(nameof(AmazonFeeMappingSlot) + filter.BindingId.ToString(), filter, typeof(BCFeeMapping));

		AmazonFeeMappingCacheKey feeMappingCacheKey = new(filter.FeeType, filter.FeeDescription, filter.PaymentMethodMappingId);

		if (!slot.Fees.TryGetValue(feeMappingCacheKey, out BCFeeMapping cachedFeeMapping))
			return false;

		feeMapping = cachedFeeMapping;

		return true;
	}

	/// <inheritdoc/>
	public void Prefetch(AmazonBCFeeMappingSlotFilter filter)
	{
		Fees.Clear();

		foreach (PXDataRecord row in PXDatabase.SelectMulti<BCFeeMapping>(
				new PXAliasedDataField<BCFeeMapping.bindingID>(),
				new PXAliasedDataField<BCFeeMapping.entryTypeID>(),
				new PXAliasedDataField<BCFeeMapping.paymentMappingID>(),
				new PXAliasedDataField<BCFeeMapping.feeType>(),
				new PXDataField(nameof(BCFeeMappingExtAmazon.FeeDescription), nameof(BCFeeMapping)),
				new PXAliasedDataField<BCFeeMapping.active>(),
				new PXDataFieldValue<BCFeeMapping.bindingID>(PXDbType.Int, filter.BindingId)))
		{
			BCFeeMapping feeMapping = (BCFeeMapping)filter.Cache.CreateInstance();
			feeMapping.BindingID = row.GetInt32(0);
			feeMapping.EntryTypeID = row.GetString(1);
			feeMapping.PaymentMappingID = row.GetInt32(2);
			feeMapping.FeeType = row.GetString(3);

			var feeMappingExt = feeMapping.GetExtension<BCFeeMappingExtAmazon>();
			feeMappingExt.FeeDescription = row.GetString(4);
			feeMapping.Active = row.GetBoolean(5);

			AmazonFeeMappingCacheKey feeMappingCacheKey = new(feeMapping.FeeType, feeMappingExt.FeeDescription, feeMapping.PaymentMappingID!.Value);

			Fees[feeMappingCacheKey] = feeMapping;
		}
	}
}
