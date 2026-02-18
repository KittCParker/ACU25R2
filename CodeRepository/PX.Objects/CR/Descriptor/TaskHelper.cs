using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using PX.Async;
using PX.Common;
using PX.Data;

namespace PX.Objects.CR.Threading
{
	[PXInternalUseOnly]
	public static class TaskHelper
	{
		public static T RunSynchronously<T>(this ILongOperationManager longOperationManager, Func<CancellationToken, Task<T>> factory, bool forceRethrow = false)
		{
			var key = Guid.NewGuid();
			T result = default;
			Exception exception = null;
			longOperationManager.StartAsyncOperation(key,
			async ct =>
			{
				try
				{
					result = await factory(ct);
				}
				catch (Exception ex)
				{
					exception = ex;
					throw;
				}
			});
			longOperationManager.WaitCompletion(key);
			longOperationManager.ClearStatus(key);
			if (exception != null && forceRethrow)
				ExceptionDispatchInfo.Capture(exception).Throw();

			return result;
		}
		public static void RunSynchronously(this ILongOperationManager longOperationManager, Func<CancellationToken, Task> factory, bool forceRethrow = false)
		{
			longOperationManager.RunSynchronously(async ct => { await factory(ct); return true; }, forceRethrow);
		}


		[Obsolete]
		public static T RunSynchronously<T>(Func<Task<T>> factory)
		{
			try
			{
				if (PXLongOperation.IsLongOperationContext())
					return factory().Result;

				var key = Guid.NewGuid().ToString();
				T result = default;
				Exception ex = null;

				PXLongOperation.StartOperation(key, () =>
				{
					try
					{
						result = factory().Result;
					}
					catch (Exception e)
					{
						ex = e;
					}
				});

				PXLongOperation.WaitCompletion(key);
				PXLongOperation.ClearStatus(key);

				if (ex != null)
					ExceptionDispatchInfo.Capture(ex).Throw();

				return result;
			}
			catch (AggregateException ae)
			{
				RethrowInnerPXException(ae);
				// hack: never get here, just for compiler
				return default;
			}
		}

		[Obsolete]
		public static void RunSynchronously(Func<Task> factory)
		{
			RunSynchronously(() => factory().ContinueWith(t => true, TaskContinuationOptions.OnlyOnRanToCompletion));
		}

		[Obsolete]
		private static void RethrowInnerPXException(AggregateException ae)
		{
			Exception exception = ae;
			if (ae.InnerException is PXException pxe)
				exception = pxe;
			ExceptionDispatchInfo.Capture(exception).Throw();
		}
	}
}
