using PX.Data;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction;

namespace PX.Objects.IN.InventoryRelease.Utility
{
	public static class PXCacheExtensions
	{
		public static void PersistInserted(this PXCache cache)
		{
			foreach (object item in cache.Inserted)
			{
				try
				{
					cache.PersistInserted(item);
				}
				finally
				{
					cache.ResetPersisted(item);

					if (cache.Interceptor is StatusAccumulatorAttribute interceptor)
						interceptor.ResetPersisted(item);
				}
			}
		}
	}
}
