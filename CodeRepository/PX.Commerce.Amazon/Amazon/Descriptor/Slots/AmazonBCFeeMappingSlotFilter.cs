#nullable enable
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects.BC.Descriptor.Slots;

/// <summary>
/// Represents a filter for fetching <see cref="BCFeeMapping"/> records for <see cref="IPrefetchable{Paramter}"/>. 
/// </summary>
public class AmazonBCFeeMappingSlotFilter : BCFeeMappingSlotFilter
{
	/// <summary>
	/// Gets or sets the fee description the <see cref="BCFeeMapping"/> stores.
	/// </summary>
	public required string FeeDescription { get; set; }

	/// <inheritdoc/>
	public override bool Equals(object obj)
	{
		if (obj is not AmazonBCFeeMappingSlotFilter filter)
			return false;

		return base.Equals(obj)			
			&& string.Equals(FeeDescription, filter.FeeDescription);
	}

	/// <inheritdoc/>
	public override int GetHashCode()
	{
		int hashCode = base.GetHashCode();
		hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(FeeDescription);
		return hashCode;
	}
}
