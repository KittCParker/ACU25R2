using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.PM;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Compilation;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class EPClockInTimerMaint : PXGraph<EPClockInTimerMaint>
	{
		#region DACs

		[PXHidden]
		[PXBreakInheritance]
		public class EPClockInTimerDataCurrent : EPClockInTimerData
		{
			public new abstract class timerDataID : BqlInt.Field<timerDataID> { }
			public new abstract class employeeID : BqlInt.Field<employeeID> { }
			public new abstract class timeLogTypeID : BqlString.Field<timeLogTypeID> { }
			public new abstract class summary : BqlString.Field<summary> { }
			public new abstract class documentNbr : BqlString.Field<documentNbr> { }
			public new abstract class relatedEntityType : BqlString.Field<relatedEntityType> { }
			public new abstract class relatedEntityID : BqlGuid.Field<relatedEntityID> { }
			public new abstract class startDate : BqlDateTime.Field<startDate> { }
			public new abstract class timeSpent : BqlInt.Field<timeSpent> { }
		}

		#endregion

		#region Views

		[PXViewName(Messages.AvailableTimersViewName)]
		[PXReadOnlyView]
		public PXSelect<EPClockInTimerDataCurrent> AvailableTimers;
		public virtual IEnumerable availableTimers() => AvailableTimers.Cache.Cached;

		[PXViewName(Messages.ActiveTimersViewName)]
		public PXSelectJoin<EPClockInTimerData,
			InnerJoin<EPEmployee, On<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>>,
			Where<EPClockInTimerData.employeeID, Equal<EPEmployee.bAccountID>>,
			OrderBy<Desc<EPClockInTimerData.startDate>>> ActiveTimers;

		[PXHidden]
		public PXSelect<EPEmployee,
			Where<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>> CurrentEmployee;

		[PXHidden]
		public PXSelectJoin<EPClockInTimerData,
			InnerJoin<EPEmployee, On<EPEmployee.userID, Equal<Current<AccessInfo.userID>>,
				And<EPEmployeeClockIn.activeClockInTimerID, Equal<EPClockInTimerData.timerDataID>>>>,
			Where<EPClockInTimerData.employeeID, Equal<EPEmployee.bAccountID>>> CurrentTimer;

		[PXHidden]
		public PXSelect<EPTimeLogType> TimeLogTypes;

		[PXHidden]
		public PXSelect<EPTimeLog> TimeLogs;

		#endregion

		#region Actions

		public PXAction<EPClockInTimerDataCurrent> clockIn;
		[PXUIField(DisplayName = "Clock In")]
		[PXButton]
		public virtual IEnumerable ClockIn(PXAdapter adapter)
		{
			EPClockInTimerData currentTimer = AvailableTimers.Current;
			EPEmployee employee = CurrentEmployee.Current ?? CurrentEmployee.Select();
			EPEmployeeClockIn clockInEmployee = employee?.GetExtension<EPEmployeeClockIn>();

			if (currentTimer != null && clockInEmployee != null)
			{
				StopInProgressTimers();
				currentTimer.StartDate = DateTime.UtcNow;

				currentTimer = ActiveTimers.Cache.Insert(currentTimer) as EPClockInTimerData;
				ClearCurrentTimer();
				Actions.PressSave();

				if (currentTimer != null)
				{
					clockInEmployee.ActiveClockInTimerID = currentTimer.TimerDataID;
					CurrentEmployee.Update(employee);
					Actions.PressSave();
				}
			}

			ClearCurrentTimer();
			AvailableTimers.View.RequestRefresh();
			ActiveTimers.View.RequestRefresh();

			return adapter.Get();
		}

		public PXAction<EPClockInTimerData> start;
		[PXUIField(DisplayName = "Start")]
		[PXButton]
		public virtual IEnumerable Start(PXAdapter adapter)
		{
			EPClockInTimerData currentTimer = ActiveTimers.Current;
			EPEmployee employee = CurrentEmployee.Current ?? CurrentEmployee.Select();
			EPEmployeeClockIn clockInEmployee = employee?.GetExtension<EPEmployeeClockIn>();

			if (currentTimer != null && clockInEmployee != null)
			{
				StopInProgressTimers();
				currentTimer.StartDate = DateTime.UtcNow;

				currentTimer = ActiveTimers.Cache.Update(currentTimer) as EPClockInTimerData;
				if (currentTimer != null)
				{
					clockInEmployee.ActiveClockInTimerID = currentTimer.TimerDataID;
					CurrentEmployee.Update(employee);
					Actions.PressSave();
				}
			}

			AvailableTimers.View.RequestRefresh();
			ActiveTimers.View.RequestRefresh();

			return adapter.Get();
		}

		public PXAction<EPClockInTimerData> stop;
		[PXUIField(DisplayName = "Stop")]
		[PXButton]
		public virtual IEnumerable Stop(PXAdapter adapter)
		{
			EPClockInTimerData currentTimer = ActiveTimers.Current;
			EPEmployee employee = CurrentEmployee.Current ?? CurrentEmployee.Select();
			EPEmployeeClockIn clockInEmployee = employee?.GetExtension<EPEmployeeClockIn>();

			if (currentTimer != null && clockInEmployee != null)
			{
				ActiveTimers.Cache.Delete(currentTimer);

				if (clockInEmployee.ActiveClockInTimerID == currentTimer.TimerDataID)
				{
					clockInEmployee.ActiveClockInTimerID = null;
					CurrentEmployee.Update(employee);
				}

				if (currentTimer.Status != EPTimerStatus.Paused)
				{
					InsertTimeLog(currentTimer);
				}

				Actions.PressSave();
			}

			AvailableTimers.View.RequestRefresh();
			ActiveTimers.View.RequestRefresh();

			return adapter.Get();
		}

		public PXAction<EPClockInTimerData> pause;
		[PXUIField(DisplayName = "Pause")]
		[PXButton]
		public virtual IEnumerable Pause(PXAdapter adapter)
		{
			EPClockInTimerData currentTimer = ActiveTimers.Current;
			EPEmployee employee = CurrentEmployee.Current ?? CurrentEmployee.Select();
			EPEmployeeClockIn clockInEmployee = employee?.GetExtension<EPEmployeeClockIn>();

			if (currentTimer != null && clockInEmployee != null)
			{
				int timeSpentSec = InsertTimeLog(currentTimer);
				currentTimer.StartDate = DateTime.UtcNow;
				currentTimer.TimeSpent = (currentTimer.TimeSpent ?? 0) + timeSpentSec;

				currentTimer = ActiveTimers.Cache.Update(currentTimer) as EPClockInTimerData;
				if (currentTimer != null && currentTimer.TimerDataID == clockInEmployee.ActiveClockInTimerID)
				{
					clockInEmployee.ActiveClockInTimerID = null;
					CurrentEmployee.Update(employee);

					Actions.PressSave();
				}
			}

			AvailableTimers.View.RequestRefresh();
			ActiveTimers.View.RequestRefresh();

			return adapter.Get();
		}

		public PXAction<EPClockInTimerData> open;
		[PXUIField]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual void Open()
		{
			EPClockInTimerData timerData = ActiveTimers.Current;

			if (timerData != null && timerData.RelatedEntityType != null && timerData.RelatedEntityID != null)
			{
				EntityHelper entityHelper = new EntityHelper(this);
				Type entityType = PXBuildManager.GetType(timerData.RelatedEntityType, false);
				object row = entityType != null ? entityHelper.GetEntityRow(entityType, timerData.RelatedEntityID) : null;
				Type graphType = row != null ? entityHelper.GetPrimaryGraphType(row, false) : null;
				string screenID = graphType != null ? PXSiteMap.Provider.GetScreenIdByGraphType(graphType) : null;

				if (screenID != null && PXSiteMap.Provider.FindSiteMapNodeByScreenID(screenID) != null)
				{
					entityHelper.NavigateToRow(timerData.RelatedEntityType, timerData.RelatedEntityID, PXRedirectHelper.WindowMode.NewWindow);
				}
				else
				{
					throw new PXException(Messages.ProjectTaskNoAccessRight,
						PXSiteMap.Provider.FindSiteMapNodeUnsecure(graphType)?.Title,
						screenID);
				}
			}
		}

		public PXAction<EPClockInTimerData> openProjectTask;
		[PXUIField]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual void OpenProjectTask()
		{
			const string projectTaskListScreenID = "PM3020PL";

			if (PXSiteMap.Provider.FindSiteMapNodeByScreenID(projectTaskListScreenID) != null)
			{
				throw new PXRedirectByScreenIDException(projectTaskListScreenID, PXBaseRedirectException.WindowMode.Same) { TargetFrame = "top" };
			}
			else
			{
				Type graphType = typeof(ProjectTaskEntry);

				throw new PXException(Messages.ProjectTaskNoAccessRight,
					PXSiteMap.Provider.FindSiteMapNodeUnsecure(graphType)?.Title,
					PXSiteMap.Provider.GetScreenIdByGraphType(graphType));
			}
		}

		public PXAction<EPClockInTimerData> initCurrentDocument;
		[PXUIField]
		[PXButton]
		public virtual IEnumerable InitCurrentDocument(PXAdapter adapter)
		{
			ClearCurrentTimer();

			const string screenId = "ScreenId";
			const char queryParamsSeparator = '&';
			if (adapter.CommandArguments == null ||
				!adapter.CommandArguments.Contains(queryParamsSeparator))
			{
				return adapter.Get();
			}

			PXGraph graph = null;
			IClockInClockOut timerExtension = null;
			string[] queryParams = adapter.CommandArguments.TrimEnd().Split(queryParamsSeparator);
			string screenID = queryParams.Where(param => param.StartsWith(screenId)).FirstOrDefault()?.Split('=')?[1];

			if (queryParams != null && screenID != null)
			{
				timerExtension = GetTimerExtension(out graph, screenID);
			}

			if (timerExtension != null)
			{
				var keys = new Dictionary<string, string>();
				foreach (var keyParam in queryParams)
				{
					var keyValuePair = keyParam.Split('=');
					keys.Add(keyValuePair[0], ParseQueryParamValue(keyValuePair[1]));
				}

				if (keys.Count() > 0)
				{
					Guid? relatedEntityID = timerExtension.SelectEntityID(keys);
					int? employeeID = CurrentEmployee.SelectSingle(null)?.BAccountID;

					if (employeeID != null && relatedEntityID != null)
					{
						EPClockInTimerDataCurrent timerDataCurrent = PXSelect<EPClockInTimerDataCurrent,
							Where<EPClockInTimerDataCurrent.employeeID, Equal<Required<EPClockInTimerDataCurrent.employeeID>>,
								And<EPClockInTimerDataCurrent.relatedEntityID, Equal<Required<EPClockInTimerDataCurrent.relatedEntityID>>>>>.SelectSingleBound(this, null, employeeID, relatedEntityID);
						if (timerDataCurrent == null)
						{
							TimeLogData data = timerExtension.GetTimeLogData(relatedEntityID);
							EPClockInTimerDataCurrent row = new EPClockInTimerDataCurrent()
							{
								EmployeeID = employeeID,
								RelatedEntityID = relatedEntityID,
								RelatedEntityType = graph.GetPrimaryCache().GetItemType().FullName,
								DocumentNbr = data.DocumentNbr,
								Summary = data.Summary
							};
							AvailableTimers.Insert(row);
						}
						else
						{
							ClearCurrentTimer();
						}
					}
				}
			}

			return adapter.Get();
		}

		#endregion

		#region Protected Methods

		protected virtual IClockInClockOut GetTimerExtension(out PXGraph graph, string screenID)
		{
			graph = null;
			PXSiteMapNode screenNode = PXSiteMap.Provider.FindSiteMapNodeByScreenID(screenID);

			if (screenNode != null)
			{
				Type graphType = PXBuildManager.GetType(screenNode.GraphType, false);

				if (graphType != null)
				{
					graph = CreateInstance(graphType);

					if (graph != null)
					{
						return graph.FindImplementation<IClockInClockOut>();
					}
				}
			}

			return null;
		}

		protected virtual string ParseQueryParamValue(string paramValue)
		{
			return HttpUtility.UrlDecode(paramValue).Trim().TrimEnd('+');
		}

		protected virtual void StopInProgressTimers()
		{
			EPClockInTimerData prevTimer = CurrentTimer.SelectSingle();
			if (prevTimer != null && prevTimer.StartDate != null)
			{
				DateTime startDate = prevTimer.StartDate.Value;
				DateTime endDate = DateTime.UtcNow;
				int timeSpentSec = (int)(endDate - startDate).TotalSeconds;
				prevTimer.TimeSpent = (prevTimer.TimeSpent ?? 0) + timeSpentSec;

				CurrentTimer.Update(prevTimer);

				if (prevTimer.Status != EPTimerStatus.Paused)
				{
					InsertTimeLog(prevTimer);
				}
			}
		}

		protected virtual int InsertTimeLog(EPClockInTimerData timerData)
		{
			DateTime startDateUtc = timerData.StartDate.Value;
			DateTime endDateUtc = DateTime.UtcNow;
			int timeSpentSec = (int)(endDateUtc - startDateUtc).TotalSeconds;
			int timeSpent = (int)Math.Ceiling((endDateUtc - startDateUtc).TotalMinutes);

			string reportedInTimeZone = null;
			DateTime startDate = startDateUtc;
			DateTime endDate = endDateUtc;

			//For EPClockInTimerData we store dates in UTC and never convert to the specific time zone.
			//For PXTimeZoneInfo we store dates in UTC but convert to the specific time zone on the UI (through the PXDBDateAndTime attribute).
			//As a result, before setting the values to EPTimeLog - we should convert them from UTC to the local time zone.
			PXTimeZoneInfo timeZoneInfo = LocaleInfo.GetTimeZone();
			if (timeZoneInfo != null)
			{
				reportedInTimeZone = timeZoneInfo.Id;
				startDate = PXTimeZoneInfo.ConvertTimeFromUtc(startDateUtc, timeZoneInfo);
				endDate = PXTimeZoneInfo.ConvertTimeFromUtc(endDateUtc, timeZoneInfo);
			}

			TimeLogs.Insert(new EPTimeLog()
			{
				EmployeeID = timerData.EmployeeID,
				RelatedEntityType = timerData.RelatedEntityType,
				RelatedEntityID = timerData.RelatedEntityID,
				TimeLogTypeID = timerData.TimeLogTypeID,
				DocumentNbr = timerData.DocumentNbr,
				Summary = timerData.Summary,
				ReportedInTimeZoneID = reportedInTimeZone,
				StartDate = startDate,
				EndDate = endDate,
				StartDateReported = startDate,
				EndDateReported = endDate,
				TimeSpent = timeSpent
			});

			return timeSpentSec;
		}

		#endregion

		#region Private Methods

		private void ClearCurrentTimer()
		{
			AvailableTimers.Cache.Clear();
			AvailableTimers.Cache.ClearQueryCache();
		}

		#endregion
	}
}
