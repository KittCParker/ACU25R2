using PX.Commerce.Core;
using PX.Data;

namespace PX.Commerce.Objects
{
	public abstract class LocationProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorSingleBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
	}
}
