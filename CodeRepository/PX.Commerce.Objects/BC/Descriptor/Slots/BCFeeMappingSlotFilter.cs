#nullable enable
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects.BC.Descriptor.Slots;

/// <summary>
/// Represents a filter for fetching <see cref="BCFeeMapping"/> records for <see cref="IPrefetchable{Paramter}"/>. 
/// </summary>
public class BCFeeMappingSlotFilter
{
	/// <summary>
	/// Gets or sets the binding id the <see cref="BCFeeMapping"/> record belongs to.
	/// </summary>
	public required int BindingId { get; set; }

	/// <summary>
	/// Gets or sets the fee type the <see cref="BCFeeMapping"/> stores.
	/// </summary>
	public required string FeeType { get; set; }

	/// <summary>
	/// Gets or sets the <see cref="BCPaymentMethods.PaymentMappingID"/> the <see cref="BCFeeMapping"/> record belongs to.
	/// </summary>
	public required int PaymentMethodMappingId { get; set; }

	/// <summary>
	/// Gets or sets the <see cref="PXCache"/> that stores the <see cref="BCFeeMapping"/> record.
	/// </summary>
	public required PXCache<BCFeeMapping> Cache { get; set; }

	/// <inheritdoc/>
	public override bool Equals(object obj)
	{
		if (obj is not BCFeeMappingSlotFilter filter)
			return false;

		return BindingId == filter.BindingId
			&& PaymentMethodMappingId == filter.PaymentMethodMappingId
			&& string.Equals(FeeType, filter.FeeType);
	}

	/// <inheritdoc/>
	public override int GetHashCode()
	{
		int hashCode = 1697300429;
		hashCode = hashCode * -1521134295 + BindingId.GetHashCode();
		hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(FeeType);
		hashCode = hashCode * -1521134295 + PaymentMethodMappingId.GetHashCode();
		return hashCode;
	}
}
