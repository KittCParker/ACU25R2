using PX.Data;
using PX.Objects.CR;
using System;

namespace PX.Objects.PR
{
	public static class PRDateTime
	{
		/// <summary>
		/// See https://stackoverflow.com/a/32034722/2528023
		/// </summary>
		/// <param name="date"></param>
		/// <returns></returns>
		public static int GetQuarter(this DateTime date)
		{
			return (date.Month + 2) / 3;
		}

		public static int[] GetQuarterMonths(this DateTime date)
		{
			var quarter = GetQuarter(date);
			return new int[] { quarter * 3 - 2, quarter * 3 - 1, quarter * 3 };
		}

		public static DateTime? GetMinDate(DateTime? date1, DateTime? date2)
		{
			return DateTime.Compare(date1.GetValueOrDefault(), date2.GetValueOrDefault()) < 0 ? date1 : date2;
		}

		public static DateTime? GetMaxDate(DateTime? date1, DateTime? date2)
		{
			return DateTime.Compare(date1.GetValueOrDefault(), date2.GetValueOrDefault()) > 0 ? date1 : date2;
		}

		public static int GetDaysInPeriod(DateTime? startDate, DateTime? endDate)
		{
			return Math.Max((endDate - startDate).Value.Days + 1, 0);
		}

		public static int GetWorkingDaysInPeriod(PXGraph graph, DateTime startDate, DateTime endDate, string calendarID)
		{
			int workingDays = 0;
			if (startDate == null || endDate == null)
			{
				return workingDays;
			}

			DateTime currentDate = new DateTime(startDate.Year, startDate.Month, startDate.Day);
			while (DateTime.Compare(currentDate, endDate) < 1)
			{
				if (CalendarHelper.IsWorkDay(graph, calendarID, currentDate))
				{
					workingDays++;
				}
				currentDate = currentDate.AddDays(1);
			}
			return workingDays;
		}
	}
}
