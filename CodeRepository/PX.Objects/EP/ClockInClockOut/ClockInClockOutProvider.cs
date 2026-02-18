using PX.Common;
using PX.Data;
using PX.Objects.CS;
using System;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	internal sealed class ClockInClockOutProvider : IClockInClockOutProvider
	{
		public (DateTime? startDate, int? timeSpent, string summary, string status)? GetCurrentClockInTimerData()
		{
			(DateTime? startDate, int? timeSpent, string summary, string status)? result = (null, null, null, EPTimerStatus.Unavailable);
			string timerScreenID = PXSiteMap.Provider.GetScreenIdByGraphType(typeof(EPClockInTimerMaint));

			if (PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>() && PXSiteMap.Provider.FindSiteMapNodeByScreenID(timerScreenID) != null)
			{
				EPClockInTimerMaint clockInTimerMaint = PXGraph.CreateInstance<EPClockInTimerMaint>();
				EPEmployee currentEmployee = clockInTimerMaint.CurrentEmployee.SelectSingle();

				if (currentEmployee != null)
				{
					EPClockInTimerData currentTimer = clockInTimerMaint.CurrentTimer.SelectSingle() ?? clockInTimerMaint.ActiveTimers.SelectSingle();
					result = currentTimer != null
						? (currentTimer.StartDate, currentTimer.TimeSpent, $"{currentTimer.EntityName} {currentTimer.DocumentNbr}", currentTimer.Status)
						: (null, null, null, null);
				}
			}

			return result;
		}
	}
}
