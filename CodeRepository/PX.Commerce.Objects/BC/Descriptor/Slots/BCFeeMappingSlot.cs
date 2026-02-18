#nullable enable
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects.BC.Descriptor.Slots;

/// <summary>
/// Provides a functionality to load and cache <see cref="BCFeeMapping"/> records by the specified filter <see cref="BCFeeMappingSlotFilter"/>.
/// </summary>
public class BCFeeMappingSlot : IPrefetchable<BCFeeMappingSlotFilter>
{
	private Dictionary<FeeMappingCacheKey, BCFeeMapping> Fees { get; } = [];

	/// <summary>
	/// Gets the <see cref="BCFeeMapping"/> record by the specified <paramref name="filter"/>.
	/// </summary>
	/// <param name="filter">The filter to get the specific <see cref="BCFeeMapping"/>.</param>
	/// <param name="feeMapping">The found cached record of the <see cref="BCFeeMapping"/>.</param>
	/// <returns>True, if the cache contains the matched to the filter value; otherwise - false.</returns>
	public static bool TryGetValue(BCFeeMappingSlotFilter filter, out BCFeeMapping? feeMapping)
	{
		feeMapping = null;
		BCFeeMappingSlot slot = PXDatabase.GetSlot<BCFeeMappingSlot, BCFeeMappingSlotFilter>(nameof(BCFeeMappingSlot) + filter.BindingId.ToString(), filter, typeof(BCFeeMapping));

		FeeMappingCacheKey feeMappingCacheKey = new(filter.FeeType, filter.PaymentMethodMappingId);

		if (!slot.Fees.TryGetValue(feeMappingCacheKey, out BCFeeMapping cachedFeeMapping))
			return false;

		feeMapping = cachedFeeMapping;

		return true;
	}

	/// <inheritdoc/>
	public void Prefetch(BCFeeMappingSlotFilter filter)
	{
		Fees.Clear();

		foreach (PXDataRecord row in PXDatabase.SelectMulti<BCFeeMapping>(
				new PXAliasedDataField<BCFeeMapping.bindingID>(),
				new PXAliasedDataField<BCFeeMapping.entryTypeID>(),
				new PXAliasedDataField<BCFeeMapping.paymentMappingID>(),
				new PXAliasedDataField<BCFeeMapping.feeType>(),
				new PXAliasedDataField<BCFeeMapping.active>(),
				new PXDataFieldValue<BCFeeMapping.bindingID>(PXDbType.Int, filter.BindingId)))
		{
			BCFeeMapping feeMapping = (BCFeeMapping)filter.Cache.CreateInstance();
			feeMapping.BindingID = row.GetInt32(0);
			feeMapping.EntryTypeID = row.GetString(1);
			feeMapping.PaymentMappingID = row.GetInt32(2);
			feeMapping.FeeType = row.GetString(3);
			feeMapping.Active = row.GetBoolean(4);

			FeeMappingCacheKey feeMappingCacheKey = new(feeMapping.FeeType, feeMapping.PaymentMappingID!.Value);

			Fees[feeMappingCacheKey] = feeMapping;
		}
	}
}
