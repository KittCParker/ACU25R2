#nullable enable

using PX.Commerce.Core;
using PX.Data;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public interface IAvailabilityParsableService<TResult>
		where TResult : ILocalEntity
	{
		TResult ParseResult(PXResult row);
	}
}
