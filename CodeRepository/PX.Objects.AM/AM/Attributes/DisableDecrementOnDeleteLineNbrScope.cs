using System;
using PX.Data;
using PX.Objects.Common;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Represents a scope used to shut down <see cref="PXLineNbrAttribute"/> DecrementOnDelete option.
	/// </summary>
	public class DisableDecrementOnDeleteLineNbrScope : OverrideAttributePropertyScope<PXLineNbrAttribute, bool>
	{
		public DisableDecrementOnDeleteLineNbrScope(PXCache cache, params Type[] fields)
			: base(
				cache,
				fields,
				(lineNbrAttribute, value) => lineNbrAttribute.DecrementOnDelete = value,
				(lineNbrAttribute) => lineNbrAttribute.DecrementOnDelete,
				false)
		{ }
	}
}
