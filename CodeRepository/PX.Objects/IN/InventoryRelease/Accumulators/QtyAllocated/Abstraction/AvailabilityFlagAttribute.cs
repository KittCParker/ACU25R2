using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction
{
	[PXBool]
	public class AvailabilityFlagAttribute : PXAggregateAttribute
	{
		public AvailabilityFlagAttribute(Type referenceField, Type flagField)
		{
			_Attributes.Add(
				new PXDefaultAttribute(BqlTemplate.OfCommand<
					SelectFrom<INAvailabilityScheme>.
					Where<INAvailabilityScheme.availabilitySchemeID.IsEqual<BqlPlaceholder.A.AsField.FromCurrent>>>
					.Replace<BqlPlaceholder.A>(referenceField)
					.ToType())
				{
					SourceField = flagField,
					CacheGlobal = true,
					PersistingCheck = PXPersistingCheck.Nothing
				});
		}

		public AvailabilityFlagAttribute(bool @default)
		{
			_Attributes.Add(new PXUnboundDefaultAttribute(@default));
		}
	}
}
