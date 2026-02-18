using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PX.Common;
using PX.Data;
using PX.Objects.FS;
using PX.Objects.FS.Interfaces;
using static PX.Objects.FS.SchedulerDatesFilter;

namespace PX.Objects.FS.Services
{
	internal class SchedulerDataHandler : ISchedulerDataHandler 
	{
		public void StoreDatesFilter(SchedulerDatesFilter filter, string screenId)
		{
			string key = GetSessionKey(screenId);
			PXContext.SessionTyped<SchedulerSession>().PeriodInfos[key] = filter;
		}

		public SchedulerDatesFilter LoadDatesFilter(string screenId)
		{
			string key = GetSessionKey(screenId);
			var filter = PXContext.SessionTyped<SchedulerSession>().PeriodInfos[key];
			var initialDate = PXContext.GetBusinessDate() ?? PXTimeZoneInfo.Today; // Demo: new DateTime(2020, 8, 5)
			filter = (filter?.PeriodKind != null) ? filter : new SchedulerDatesFilter()
			{
				FilterBusinessHours = true,
				PeriodKind = (int?)FilterPeriodKind.Day,
				DateBegin = initialDate,
				DateEnd = initialDate.AddDays(1),
				DateSelected = initialDate,
			};
			return filter;
		}

		private static string GetSessionKey(string screenId)
		{
			return $"_scheduler";
			//return $"{screenId}_scheduler";
			//return $"{PXContext.GetScreenID()}_scheduler";
		}
	}
}
