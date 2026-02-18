#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public interface IStockItemFetchAvailabilityService<TResult> : IFetchAvailabilityService<TResult>
		where TResult : ILocalEntity
	{ }
}
