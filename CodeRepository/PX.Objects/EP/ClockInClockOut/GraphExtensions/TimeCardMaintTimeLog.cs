using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Web.Compilation;
using static PX.Objects.EP.TimeCardMaint;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class TimeCardMaintTimeLog : PXGraphExtension<TimeCardMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();

		public override void Initialize()
		{
			base.Initialize();

			string startDate_date_fieldName = typeof(EPTimeLog.startDateReported).Name + PXDBDateAndTimeAttribute.DATE_FIELD_POSTFIX;
			string startDate_time_fieldName = typeof(EPTimeLog.startDateReported).Name + PXDBDateAndTimeAttribute.TIME_FIELD_POSTFIX;

			Base.FieldUpdating.AddHandler(typeof(EPTimeLog), startDate_date_fieldName, EPTimeLog_StartDate_Date_FieldUpdating);
			Base.FieldUpdating.AddHandler(typeof(EPTimeLog), startDate_time_fieldName, EPTimeLog_StartDate_Time_FieldUpdating);

			string endDate_date_fieldName = typeof(EPTimeLog.endDateReported).Name + PXDBDateAndTimeAttribute.DATE_FIELD_POSTFIX;
			string endDate_time_fieldName = typeof(EPTimeLog.endDateReported).Name + PXDBDateAndTimeAttribute.TIME_FIELD_POSTFIX;

			Base.FieldUpdating.AddHandler(typeof(EPTimeLog), endDate_date_fieldName, EPTimeLog_EndDate_Date_FieldUpdating);
			Base.FieldUpdating.AddHandler(typeof(EPTimeLog), endDate_time_fieldName, EPTimeLog_EndDate_Time_FieldUpdating);
		}

		[PXViewName(Messages.TimeLogsViewName)]
		public PXSelect<EPTimeLog, Where<EPTimeLog.employeeID, Equal<Current<EPTimeCard.employeeID>>>, OrderBy<Asc<EPTimeLog.startDate>>> TimeLogs;
		public virtual IEnumerable timeLogs()
		{
			object[] pars = new object[0];
			BqlCommand cmd = TimeLogs.View.BqlSelect;

			if (Base.Document.Current?.WeekID != null)
			{
				int weekId = Base.Document.Current.WeekID.Value;

				cmd = cmd.WhereAnd<Where<EPTimeLog.startDateReported, GreaterEqual<P.AsDateTime>, And<EPTimeLog.startDateReported, LessEqual<P.AsDateTime>,
					Or<EPTimeLog.endDateReported, GreaterEqual<P.AsDateTime>, And<EPTimeLog.endDateReported, LessEqual<P.AsDateTime>>>>>>();

				DateTime startDate = PXWeekSelector2Attribute.GetWeekStartDate(Base, weekId);
				DateTime endDate = PXWeekSelector2Attribute.GetWeekEndDate(Base, weekId);

				pars = new object[] { startDate, endDate, startDate, endDate };
			}

			List<object> records = new PXView(Base, false, cmd).SelectMulti(pars);

			if (records.Count() > 0 && Base.Document.Cache.GetStatus(Base.Document.Current) == PXEntryStatus.Inserted)
			{
				TimeLogs.Cache.IsDirty = true;
			}

			return records;
		}

		public PXAction<EPTimeCard> open;
		[PXUIField]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual void Open()
		{
			EPTimeLog timeLog = TimeLogs.Current;

			if (timeLog != null)
			{
				EntityHelper entityHelper = new EntityHelper(Base);
				entityHelper.NavigateToRow(timeLog.RelatedEntityType, timeLog.RelatedEntityID, PXRedirectHelper.WindowMode.NewWindow);
			}
		}

		public PXAction<EPTimeCard> PreloadFromTimeLog;
		[PXUIField(DisplayName = "Load from Time Log")]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable preloadFromTimeLog(PXAdapter adapter)
		{
			const int oneDayInMinutes = 1440;

			if (Base.Document.Current?.WeekID == null) return adapter.Get();

			int weekId = Base.Document.Current.WeekID.Value;
			DateTime weekStartDate = PXWeekSelector2Attribute.GetWeekStartDate(Base, weekId);
			DateTime weekEndDate = PXWeekSelector2Attribute.GetWeekEndDateTime(Base, weekId);

			PXTimeZoneInfo timeZoneLocal = LocaleInfo.GetTimeZone();
			Dictionary<string, IClockInClockOut> relatedGraphDict = new Dictionary<string, IClockInClockOut>();

			foreach (EPTimeLog timeLog in TimeLogs.Select())
			{
				DateTime startDate = timeLog.StartDateReported.Value;
				DateTime endDate = timeLog.EndDateReported.Value;
				int dayCount = (int)(endDate.Date - startDate.Date).TotalDays + 1;

				for (int i = 0; i < dayCount; i++)
				{
					bool isFirstDay = i == 0;
					bool isLastDay = i == dayCount - 1;

					DateTime date = isFirstDay ? startDate : startDate.AddDays(i).Date;
					int timeSpent;

					if (isLastDay)
					{
						timeSpent = (int)Math.Ceiling((endDate - date).TotalMinutes);
					}
					else if (isFirstDay)
					{
						timeSpent = (int)Math.Ceiling((TimeSpan.FromMinutes(oneDayInMinutes) - startDate.TimeOfDay).TotalMinutes);
					}
					else
					{
						timeSpent = oneDayInMinutes;
					}

					if (date >= weekStartDate && date <= weekEndDate)
					{
						EPTimecardDetail activity = new EPTimecardDetail();

						EPEarningType earningType = SelectFrom<EPEarningType>.
							InnerJoin<EPTimeLogType>.On<EPTimeLogType.earningTypeID.IsEqual<EPEarningType.typeCD>>.
							Where<EPTimeLogType.timeLogTypeID.IsEqual<P.AsString>>.View.SelectSingleBound(Base, null, timeLog.TimeLogTypeID);
						if (earningType != null)
						{
							object earningTypeID = earningType.TypeCD;

							try
							{
								Base.Activities.Cache.RaiseFieldVerifying<EPTimecardDetail.earningTypeID>(activity, ref earningTypeID);
								activity.EarningTypeID = (string)earningTypeID;

								if (earningType.isBillable == true)
								{
									activity.IsBillable = true;
									activity.TimeBillable = timeSpent;
								}
							}
							catch { }
						}
						else continue;

						PMTimeActivityClockIn activityTimeLog = Base.Activities.Cache.GetExtension<PMTimeActivityClockIn>(activity);
						activityTimeLog.TimeLogID = timeLog.TimeLogID;
						activity.TimeSpent = timeSpent;
						activity.Summary = timeLog.Summary;

						activity.Date = date;
						PXTimeZoneInfo timeZoneReported = PXTimeZoneInfo.FindSystemTimeZoneById(timeLog.ReportedInTimeZoneID);
						if (timeZoneReported != null)
						{
							DateTime dateUtc = PXTimeZoneInfo.ConvertTimeToUtc(date, timeZoneReported);
							DateTime dateLocal = PXTimeZoneInfo.ConvertTimeFromUtc(dateUtc, timeZoneLocal);
							activity.Date = dateLocal;
						}

						if (!relatedGraphDict.TryGetValue(timeLog.RelatedEntityType, out IClockInClockOut clockInInterface))
						{
							PXGraph relatedGraph = GetGraphBasedOnEntityType(timeLog.RelatedEntityType);
							clockInInterface = relatedGraph?.FindImplementation<IClockInClockOut>();
							relatedGraphDict.Add(timeLog.RelatedEntityType, clockInInterface);
						}

						if (clockInInterface != null)
						{
							TimeLogData data = clockInInterface.GetTimeLogData(timeLog.RelatedEntityID);
							object projectID = data.ProjectID;
							object taskID = data.TaskID;

							try
							{
								Base.Activities.Cache.RaiseFieldVerifying<EPTimecardDetail.projectID>(activity, ref projectID);
								activity.ProjectID = (int?)projectID;

								Base.Activities.Cache.RaiseFieldVerifying<EPTimecardDetail.projectTaskID>(activity, ref taskID);
								activity.ProjectTaskID = (int?)taskID;
							}
							catch { }
						}

						activity = Base.Activities.Insert(activity);

						activity.ReportedInTimeZoneID = timeLog.ReportedInTimeZoneID;
						Base.Activities.Update(activity);

						timeLog.IsLocked = true;
						TimeLogs.Update(timeLog);
					}
				}
			}

			relatedGraphDict.Clear();
			Base.Save.Press();
			return adapter.Get();
		}

		private PXGraph GetGraphBasedOnEntityType(string entityType)
		{
			Type relatedEntityType = PXBuildManager.GetType(entityType, false);
			PXCache relatedEntityCache = Base.Caches[relatedEntityType];
			Type relatedGraphType = PXRedirectHelper.GetGraphType(relatedEntityCache);
			return PXGraph.CreateInstance(relatedGraphType);
		}

		protected virtual void _(Events.RowSelected<EPTimeCard> e)
		{
			if (e.Row == null) return;

			PreloadFromTimeLog.SetEnabled(Base.preloadFromTasks.GetEnabled() && TimeLogs.SelectSingle() != null);
		}

		protected virtual void _(Events.RowSelected<EPTimeLog> e)
		{
			if (e.Row == null) return;

			if (e.Row.IsLocked == true)
			{
				PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, false);
			}

			if (!string.IsNullOrEmpty(e.Row.RelatedEntityType) && e.Row.RelatedEntityID == null)
			{
				PXUIFieldAttribute.SetWarning<EPTimeLog.documentNbr>(e.Cache, e.Row, Messages.EPTimeLogRelatedEntityDeleted);
			}
		}

		protected virtual void _(Events.FieldUpdated<EPTimeLog.startDateReported> e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.EndDateReported is DateTime endDate)
			{
				row.TimeSpent = (int)Math.Ceiling((endDate - newValue).TotalMinutes);
			}
		}

		protected virtual void _(Events.FieldUpdated<EPTimeLog.timeSpent> e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is int newValue && row.StartDateReported is DateTime startDate)
			{
				row.EndDateReported = startDate.AddMinutes(newValue);
			}
		}

		protected virtual void _(Events.FieldUpdated<EPTimeLog.endDateReported> e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.StartDateReported is DateTime startDate)
			{
				row.TimeSpent = (int)Math.Ceiling((newValue - startDate).TotalMinutes);
			}
		}

		protected virtual void EPTimeLog_StartDate_Date_FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.StartDateReported is DateTime startDate && row.EndDateReported is DateTime endDate)
			{
				newValue = new DateTime(newValue.Year, newValue.Month, newValue.Day, startDate.Hour, startDate.Minute, startDate.Second, startDate.Millisecond, startDate.Kind);
				if (newValue > endDate)
				{
					e.NewValue = newValue;
					throw new PXSetPropertyException<EPTimeLog.endDateReported>(Messages.EPTimeLogStartDateGreaterEndDate);
				}
			}
		}

		protected virtual void EPTimeLog_StartDate_Time_FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.StartDateReported is DateTime startDate && row.EndDateReported is DateTime endDate)
			{
				newValue = new DateTime(startDate.Year, startDate.Month, startDate.Day, newValue.Hour, newValue.Minute, newValue.Second, newValue.Millisecond, startDate.Kind);
				if (newValue > endDate)
				{
					e.NewValue = newValue;
					throw new PXSetPropertyException<EPTimeLog.startDateReported>(Messages.EPTimeLogStartTimeGreaterEndTime);
				}
			}
		}

		protected virtual void EPTimeLog_EndDate_Date_FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.StartDateReported is DateTime startDate && row.EndDateReported is DateTime endDate)
			{
				newValue = new DateTime(newValue.Year, newValue.Month, newValue.Day, endDate.Hour, endDate.Minute, endDate.Second, endDate.Millisecond, endDate.Kind);
				if (newValue < startDate)
				{
					e.NewValue = newValue;
					throw new PXSetPropertyException<EPTimeLog.endDateReported>(Messages.EPTimeLogEndDateLessStartDate);
				}
			}
		}

		protected virtual void EPTimeLog_EndDate_Time_FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			EPTimeLog row = e.Row as EPTimeLog;
			if (row == null) return;

			if (e.NewValue is DateTime newValue && row.StartDateReported is DateTime startDate && row.EndDateReported is DateTime endDate)
			{
				newValue = new DateTime(endDate.Year, endDate.Month, endDate.Day, newValue.Hour, newValue.Minute, newValue.Second, newValue.Millisecond, endDate.Kind);
				if (newValue < startDate)
				{
					e.NewValue = newValue;
					throw new PXSetPropertyException<EPTimeLog.endDateReported>(Messages.EPTimeLogEndTimeLessStartTime);
				}
			}
		}

		protected virtual void _(Events.RowDeleting<EPTimeLog> e)
		{
			if (e.Row == null) return;

			EPTimecardDetail activity = PXSelect<EPTimecardDetail,
				Where<PMTimeActivityClockIn.timeLogID, Equal<Required<EPTimeLog.timeLogID>>>>.SelectSingleBound(Base, null, e.Row.TimeLogID);
			if (activity != null)
			{
				throw new PXException(Messages.EPTimeLogUsedInTimeActivity);
			}
		}

		protected virtual void _(Events.RowDeleted<EPTimecardDetail> e)
		{
			if (e.Row == null) return;

			PMTimeActivityClockIn activityTimeLog = Base.Activities.Cache.GetExtension<PMTimeActivityClockIn>(e.Row);
			if (activityTimeLog.TimeLogID != null)
			{
				EPTimecardDetail other = PXSelect<EPTimecardDetail, Where<PMTimeActivityClockIn.timeLogID, Equal<Required<EPTimeLog.timeLogID>>,
					And<EPTimecardDetail.noteID, NotEqual<Required<EPTimecardDetail.noteID>>>>>.SelectSingleBound(Base, null, activityTimeLog.TimeLogID, e.Row.NoteID);
				if (other == null)
				{
					EPTimeLog timeLog = PXSelect<EPTimeLog,
						Where<EPTimeLog.timeLogID, Equal<Required<EPTimeLog.timeLogID>>>>.SelectSingleBound(Base, null, activityTimeLog.TimeLogID);
					if (timeLog != null)
					{
						timeLog.IsLocked = false;
						TimeLogs.Update(timeLog);
					}
				}
			}
		}
	}
}
