#nullable enable
using PX.Commerce.Amazon.Sync.Utility;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Interfaces;

/// <summary>
/// Defines an interface to iterate logic over a period of time.
/// </summary>
public interface IPeriodIterator
{
	/// <summary>
	/// Iterates over a period of time, executing the specified function for each interval in the period.
	/// </summary>
	/// <typeparam name="TResult">The type of the result expected over the iteration.</typeparam>
	/// <param name="initialPeriod">The period the specified <paramref name="functionToIterate"/> to be iterated.</param>
	/// <param name="functionToIterate">The function to iterate.</param>
	IEnumerable<TResult> IterateLogicWithinPeriodByInterval<TResult>(Period initialPeriod, Func<Period, TResult> functionToIterate);
}
