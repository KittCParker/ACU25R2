using System;
using System.Threading;
using System.Threading.Tasks;
using PX.Async;
using PX.Data;

#nullable enable

namespace PX.Objects.AP.PaymentProcessor
{
	//TODO: move to platform code
	internal static class AsyncExtensions
	{
		internal static T Await<T>(this ILongOperationManager longOperationManager, Func<CancellationToken, Task<T>> method)
		{
			T result = default!;
			longOperationManager.Await(async cancellationToken =>
			{
				//do not convert to inline lambda: will break type inference
				result = await method(cancellationToken);
			});
			return result;
		}

		internal static void Await(this ILongOperationManager longOperationManager, Func<CancellationToken, Task> func)
		{
			var key = Guid.NewGuid();

			longOperationManager.StartAsyncOperation(key, func);
			longOperationManager.WaitCompletion(key);

			var details = longOperationManager.GetOperationDetails(key);
			//TODO: consider using ForceClearStatus
			longOperationManager.ClearStatus(key);

			switch (details)
			{
				//unfortunately, we'll still have Status==Completed in this case, so... special case
				case {Message: PXBaseRedirectException redirect}:
					throw redirect;
				case {Status: PXLongRunStatus.Completed or PXLongRunStatus.NotExists}:
					return;
				case {Status: PXLongRunStatus.Aborted, Message: var exception}:
					throw exception ?? new InvalidOperationException("Long operation was aborted, but no exception present");
				default:
					throw new InvalidOperationException($"Unexpected long operation status {details.Status}", details.Message);
			}
		}
	}
}
