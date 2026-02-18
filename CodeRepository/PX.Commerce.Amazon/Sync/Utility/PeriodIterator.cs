#nullable enable
using PX.Commerce.Amazon.Sync.Interfaces;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to iterate logic over a period of time.
/// </summary>
public class PeriodIterator : IPeriodIterator
{
	private const int DefaultDaysInterval = 1;

	private TimeSpan IterationInterval { get; }

	private bool UseDaySplit { get; set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="PeriodIterator"/> class with the default iteration period.
	/// </summary>
	public PeriodIterator()
		: this(TimeSpan.FromDays(DefaultDaysInterval), true)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="PeriodIterator"/> class with the specified iteration period.
	/// </summary>
	/// <param name="iterationInterval">The iteration interval.</param>
	/// <param name="useDaySplit">The value that defines if intervals to be splitte by days also..</param>
	public PeriodIterator(TimeSpan iterationInterval, bool useDaySplit)
	{
		IterationInterval = iterationInterval;
		UseDaySplit = useDaySplit;
	}

	/// <inheritdoc/>>
	public IEnumerable<TResult> IterateLogicWithinPeriodByInterval<TResult>(Period initialPeriod, Func<Period, TResult> functionToIterate)
	{
		if (initialPeriod is null)
			throw new ArgumentNullException(nameof(initialPeriod));

		if (functionToIterate is null)
			throw new ArgumentNullException(nameof(functionToIterate));

		DateTime startFrom = initialPeriod.Start;
		DateTime endWith = initialPeriod.End;

		while (startFrom < initialPeriod.End)
		{
			DateTime nextDateTime = startFrom.AddTicks(IterationInterval.Ticks);

			bool isMovedToNextDay = nextDateTime > nextDateTime.Date && nextDateTime.Date > startFrom.Date;
			if (UseDaySplit && isMovedToNextDay)
			{
				//
				// Handle day split:
				// StartFrom 01.01.2000 17:15:01
				// Interval 24h
				// 01.01.2000 17:15:01 - 01.02.2000 00:00:00
				//
				endWith = startFrom.Date.AddDays(1);
			}
			else if (nextDateTime >= initialPeriod.End)
			{
				//
				// Handle the last period:
				// EndsWith 10.01.2000 11:24:58
				// Interval 24h
				// 10.01.2000 00:00:00 - 10.01.2000 11:24:58
				//
				endWith = initialPeriod.End;
			}
			else
			{
				//
				// Handle regular period:
				// Interval 24h
				// 01.01.2000 17:15:01 - 02.01.2000 17:15:01
				//
				endWith = nextDateTime;
			}

			yield return functionToIterate(new Period(startFrom, endWith));

			startFrom = endWith;
		}
	}
}
