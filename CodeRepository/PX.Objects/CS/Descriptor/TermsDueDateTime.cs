using System;

namespace PX.Objects.CS
{
	public static class TermsDueDateTime
	{
		public static DateTime GetEndOfMonth(this DateTime date) => new DateTime(date.Year, date.Month, 1).AddMonths(1).AddDays(-1);
		public static DateTime SetDayInMonthAfter(this DateTime date, int dayNumber)
		{
			var nextDate = date.AddMonths(1);

			return new DateTime(nextDate.Year, nextDate.Month, Math.Min(DateTime.DaysInMonth(nextDate.Year, nextDate.Month), dayNumber));
		}
		public static DateTime SetDateByEndOfDecade(this DateTime date)
		{
			if (date.Day <= 10)
			{
				return new DateTime(date.Year, date.Month, 10);
			}
			else if (date.Day <= 20)
			{
				return new DateTime(date.Year, date.Month, 20);
			}
			else
			{
				var daysInMonth = DateTime.DaysInMonth(date.Year, date.Month);
				return new DateTime(date.Year, date.Month, daysInMonth);
			}
		}
	}
}
