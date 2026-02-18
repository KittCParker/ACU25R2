#nullable enable
using System;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Represents a period of time with a start and end date.
/// </summary>
public class Period
{
	/// <summary>
	/// Gets or sets the start date of the period.
	/// </summary>
	public DateTime Start { get; set; }

	/// <summary>
	/// Gets or sets the end date of the period.
	/// </summary>
	public DateTime End { get; set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="Period"/> class with the specified start and end dates.
	/// </summary>
	/// <param name="start">The start date of the period.</param>
	/// <param name="end">The end date of the period.</param>
	/// <exception cref="ArgumentException">Start date must be earlier than end date.</exception>
	public Period(DateTime start, DateTime end)
	{
		if (start >= end)
			throw new ArgumentException("start date must be earlier than end date.");

		Start = start;
		End = end;
	}
}
