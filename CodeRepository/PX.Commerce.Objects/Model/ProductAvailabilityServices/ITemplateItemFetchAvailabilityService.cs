#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public interface ITemplateItemFetchAvailabilityService<TResult> : IFetchAvailabilityService<TResult>
		where TResult : ILocalEntity
	{ }
}
