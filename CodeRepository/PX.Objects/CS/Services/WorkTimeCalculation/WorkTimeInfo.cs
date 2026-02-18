using System;
using PX.Common;

namespace PX.Objects.CS.Services.WorkTimeCalculation
{
	[PXInternalUseOnly]
	public readonly struct WorkTimeInfo : IEquatable<WorkTimeInfo>
	{
		public static readonly WorkTimeInfo Empty = new();

		public static WorkTimeInfo FromWorkTimeSpan(WorkTimeSpan workTimeSpan) => new(workTimeSpan.RoundWorkdays, workTimeSpan.RoundHours, workTimeSpan.RoundMinutes);

		public WorkTimeInfo(int workdays, int hours, int minutes)
		{
			Workdays = workdays;
			Hours    = hours;
			Minutes  = minutes;
		}

		public int Workdays { get; }
		public int Hours { get; }
		public int Minutes { get; }

		public bool Equals(WorkTimeInfo other)
		{
			return Workdays == other.Workdays && Hours == other.Hours && Minutes == other.Minutes;
		}

		public override bool Equals(object obj)
		{
			return obj is WorkTimeInfo other && Equals(other);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				var hashCode = Workdays;
				hashCode = (hashCode * 397) ^ Hours;
				hashCode = (hashCode * 397) ^ Minutes;
				return hashCode;
			}
		}
	}
}
