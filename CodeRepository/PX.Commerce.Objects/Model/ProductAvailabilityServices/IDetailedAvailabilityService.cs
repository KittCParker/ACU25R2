#nullable enable

using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public interface IDetailedAvailabilityService<TResult>: IAvailabilityParsableService<TResult>
		where TResult : ILocalEntity
	{
		FetchCommand PrepareCommand(IEnumerable<Guid?> localIDs);
		IEnumerable<TResult> Select(IEnumerable<Guid?> localIDs);
		IEnumerable<TResult> GetGroupedByResult(IEnumerable<Guid?> localIDs, WarehouseMappingInfo warehouseMappingInfo);
	}
}
