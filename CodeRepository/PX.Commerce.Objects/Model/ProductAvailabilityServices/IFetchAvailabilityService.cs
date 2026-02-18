#nullable enable

using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public interface IFetchAvailabilityService<TResult>: IAvailabilityParsableService<TResult>
		where TResult : ILocalEntity
	{
		FetchCommand PrepareCommand(DateTime? startDateTime, DateTime? endDateTime);
		IEnumerable<TResult> Select(DateTime? startDateTime, DateTime? endDateTime);
	}
}
