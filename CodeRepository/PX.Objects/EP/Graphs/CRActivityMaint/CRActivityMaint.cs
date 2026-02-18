using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Objects.CR;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System;
using PX.Objects.GL;
using PX.Objects.PM;
using PX.Objects.Common.GraphExtensions.Abstract;
using PX.Objects.CN.Common.Extensions;

namespace PX.Objects.EP
{
	public class CRActivityMaint : CRBaseActivityMaint<CRActivityMaint, CRActivity>
	{
		#region Extensions

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class EmbeddedImagesExtractor : EmbeddedImagesExtractorExtension<CRActivityMaint, CRActivity, CRActivity.body>
		{
		}

		#endregion

		#region Constants

		private static readonly EPSetup EmptyEpSetup = new EPSetup();

		#endregion

		#region Selects

		[PXHidden]
		public PXSelect<CT.Contract>
			BaseContract;

		[PXCopyPasteHiddenFields(typeof(CRActivity.body))]
		public PXSelect<CRActivity,
			Where<CRActivity.classID, Equal<CRActivityClass.activity>>>
			Activities;
                
        [PXHidden]
        [PXCopyPasteHiddenView]
        public PXSelect<CRActivity,
            Where<CRActivity.noteID, Equal<Current<CRActivity.noteID>>>>
            CurrentActivity;

        public PXSelect<PMTimeActivity,
			Where<PMTimeActivity.refNoteID, Equal<Current<CRActivity.noteID>>>>
			TimeActivitiesOld;

		public PMTimeActivityList<CRActivity>
			TimeActivity;

		#endregion

		#region Ctors
		public CRActivityMaint()
		{
			CRCaseActivityHelper.Attach(this);
		}

		#endregion

		#region Actions

		public PXDelete<CRActivity> Delete;

		public PXAction<CRActivity> MarkAsCompleted;
		[PXUIField(DisplayName = Messages.Complete)]
		[PXButton(Tooltip = Messages.MarkAsCompletedTooltip, ClosePopup = true, ShortcutCtrl = true, ShortcutChar = (char)75, OnClosingPopup = PXSpecialButtonType.Refresh)] //Ctrl + K
		public virtual void markAsCompleted()
		{
			CRActivity row = Activities.Current;
			if (row == null) return;

			if (IsDirty)
				Actions.PressSave();

			CompleteActivity(row);
		}

		public PXAction<CRActivity> MarkAsCompletedAndFollowUp;

		[PXUIField(DisplayName = Messages.CompleteAndFollowUp)]
		[PXButton(Tooltip = Messages.CompleteAndFollowUpTooltip, ClosePopup = true, ShortcutCtrl = true, ShortcutShift = true, ShortcutChar = (char)75)] //Ctrl + Shift + K
		public virtual void markAsCompletedAndFollowUp()
		{
			CRActivity row = Activities.Current;
			if (row == null) return;

			if (IsDirty)
				Actions.PressSave();

			CompleteActivity(row);

			CRActivityMaint graph = CreateInstance<CRActivityMaint>();

			CRActivity followUpActivity = (CRActivity)graph.Activities.Cache.CreateCopy(row);
			followUpActivity.NoteID = null;
			followUpActivity.ParentNoteID = row.ParentNoteID;
			followUpActivity.UIStatus = null;
			followUpActivity.PercentCompletion = null;

			if (followUpActivity.StartDate != null)
			{
				followUpActivity.StartDate = ((DateTime)followUpActivity.StartDate).AddDays(1D);
			}
			if (followUpActivity.EndDate != null)
				followUpActivity.EndDate = ((DateTime)followUpActivity.EndDate).AddDays(1D);

			graph.Activities.Insert(followUpActivity);

			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
		}

		#endregion

		#region Event Handlers

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(SearchFor<CRActivity.noteID>.Where<CRActivity.classID.IsEqual<CRActivityClass.activity>>))]
		protected virtual void _(Events.CacheAttached<CRActivity.noteID> e) { }

		[PXRemoveBaseAttribute(typeof(PXNavigateSelectorAttribute))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRActivity.subject> e) { }

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Started On")]
		[PXCustomizeBaseAttribute(typeof(EPStartDateAttribute), nameof(EPStartDateAttribute.DisplayNameDate), "Started On")]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRActivity.startDate> e) { }

		[PXCustomizeBaseAttribute(typeof(PXSelectorAttribute), nameof(PXSelectorAttribute.SelectorMode), PXSelectorMode.DisplayModeText)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRActivity.type> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PM.ProjectTask(typeof(PMTimeActivity.projectID), GL.BatchModule.TA, DisplayName = "Project Task", DefaultNotClosedTask = true)]
		protected virtual void _(Events.CacheAttached<PMTimeActivity.projectTaskID> e) { }

		protected virtual void _(Events.FieldUpdated<PMTimeActivity, PMTimeActivity.trackTime> e)
		{
			PMTimeActivity row = e.Row;
			if (row == null) return;
			if (ProjectDefaultAttribute.IsNonProject(row.ProjectID)) return;

			bool isPmNotVisible = !ProjectAttribute.IsPMVisible(BatchModule.TA);
			if (row.TrackTime == false || isPmNotVisible)
			{
				e.Cache.SetValueExt<PMTimeActivity.projectID>(row, PM.ProjectDefaultAttribute.NonProject());
			}
		}

		protected virtual void CRActivity_RowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			//TODO redesign by task #32833
			var row = (CRActivity)e.Row;
			if (row == null) return;
			row.ClassID = CRActivityClass.Activity;
		}

		protected virtual void CRActivity_RowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
		{
			var row = (CRActivity)e.Row;
			var oldRow = (CRActivity)e.OldRow;
			if (row == null || oldRow == null) return;
			row.ClassID = CRActivityClass.Activity;
		}

		[Obsolete]
		protected virtual void CRActivity_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{

		}


		protected override void _(Events.RowSelected<CRActivity> e)
		{
			CRActivity row = e.Row;
			if (row == null)
			{
				// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [false positive]
				base._(e);
				return;
			}

			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [false positive]
			var tAct = (PMTimeActivity)TimeActivity.SelectSingle();
			var tActCache = TimeActivity.Cache;
			bool wasUsed = !string.IsNullOrEmpty(tAct?.TimeCardCD) || tAct?.Billed == true;
			bool isPmVisible = ProjectAttribute.IsPMVisible(BatchModule.TA);
			bool showMinutes = EPSetupCurrent.RequireTimes == true;
			bool trackTime = tAct?.TrackTime == true;
			
			string origTimeStatus = GetOriginalTimeStatus();
			string origStatus = GetOriginalStatus(origTimeStatus);

			bool isOpenPM = origStatus == ActivityStatusListAttribute.Open;
			bool isOpen = origStatus == ActivityStatusListAttribute.Open;

			AdjustCRActivityUI();
			AdjustPMTimeActivityUI();
			AdjustButtonsUI();

			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [false positive]
			base._(e);

			return;

			void AdjustCRActivityUI()
			{
				PXDBDateAndTimeAttribute.SetTimeEnabled<CRActivity.startDate>(e.Cache, row, showMinutes && trackTime);
				PXDBDateAndTimeAttribute.SetTimeVisible<CRActivity.startDate>(e.Cache, row, showMinutes && trackTime);
				PXDBDateAndTimeAttribute.SetTimeVisible<CRActivity.endDate>(e.Cache, row, showMinutes && trackTime);

				e.Cache.AdjustUI(e.Row)
					.ForAllFields(ui => ui.Enabled = isOpen)
					.For<CRActivity.responseActivityNoteID>(ui => { if (isOpen) ui.Enabled = false; })
					.SameFor<CRActivity.responseDueDateTime>()
					.For<CRActivity.noteID>(ui => ui.Enabled = true)
					.SameFor<CRActivity.startDate>()
					.For<CRActivity.completedDate>(ui =>
					{
						ui.Visible = trackTime;
						ui.Enabled = true;
					})
					.For<CRActivity.refNoteID>(ui => ui.Enabled = e.Cache.GetValue<CRActivity.refNoteIDType>(row) != null || IsContractBasedAPI)
					.For<CRActivity.uistatus>(ui => ui.Enabled = false)
					.For<CRActivity.uistatus>(ui => ui.Visible = !trackTime);

				e.Cache.Adjust<PXDefaultAttribute>(e.Row)
					.For<CRActivity.ownerID>(ui => ui.PersistingCheck = trackTime ? PXPersistingCheck.Null : PXPersistingCheck.Nothing)
					.For<CRActivity.type>(ui => ui.PersistingCheck = PXPersistingCheck.Null);
			}

			void AdjustPMTimeActivityUI()
			{
				tActCache.AdjustUI()
					.For<PMTimeActivity.timeSpent>(ui => ui.Visible = trackTime)
					.SameFor<PMTimeActivity.approvalStatus>()
					.SameFor<PMTimeActivity.earningTypeID>()
					.SameFor<PMTimeActivity.isBillable>()
					.SameFor<PMTimeActivity.released>()
					.SameFor<PMTimeActivity.approverID>()
					.SameFor<PMTimeActivity.unionID>()
					.SameFor<PMTimeActivity.workCodeID>()
					.SameFor<PMTimeActivity.shiftID>()
					.For<PMTimeActivity.timeBillable>(ui => ui.Visible = tAct is { IsBillable: true, TrackTime: true })
					.SameFor<PMTimeActivity.arRefNbr>()
					.For<PMTimeActivity.projectID>(ui => ui.Visible = trackTime && isPmVisible)
					.SameFor<PMTimeActivity.certifiedJob>()
					.SameFor<PMTimeActivity.projectTaskID>()
					.SameFor<PMTimeActivity.costCodeID>()
					.SameFor<PMTimeActivity.labourItemID>()
					.For<PMTimeActivity.overtimeSpent>(ui => ui.Visible = false)
					.SameFor<PMTimeActivity.overtimeSpent>()
					.SameFor<PMTimeActivity.overtimeBillable>()
					.For<PMTimeActivity.projectTaskID>(ui =>
					{
						if (tAct != null)
							ui.Required = tAct.ProjectID != null && tAct.ProjectID != PM.ProjectDefaultAttribute.NonProject();
					})
					.ForAllFields(ui => ui.Enabled = isOpenPM)
					.For<PMTimeActivity.timeBillable>(ui => { if (isOpenPM) ui.Enabled = !wasUsed && tAct?.IsBillable == true; })
					.SameFor<PMTimeActivity.overtimeBillable>()
					.For<PMTimeActivity.approvalStatus>(ui => ui.Enabled = tAct is { TrackTime: true } && !wasUsed)
					.For<PMTimeActivity.released>(ui => ui.Enabled = false);
			}

			void AdjustButtonsUI()
			{
				Delete.SetEnabled(isOpen && !wasUsed);
				Insert.SetVisible(false);
				MarkAsCompleted.SetEnabled(isOpen);
				MarkAsCompleted.SetVisible(isOpen && trackTime);
				MarkAsCompletedAndFollowUp.SetVisible(false);
			}

			string GetOriginalTimeStatus()
			{
				if (tAct?.Released == true)
					return ActivityStatusListAttribute.Completed;
				return (string)this.TimeActivity.Cache.GetValueOriginal<PMTimeActivity.approvalStatus>(tAct)
					?? ActivityStatusListAttribute.Open;
			}

			string GetOriginalStatus(string originalTimeStatus)
			{
				string status = (string)this.Activities.Cache.GetValueOriginal<CRActivity.uistatus>(row)
					?? originalTimeStatus;

				if (status == ActivityStatusListAttribute.Completed)
				{
					bool? origTrackTime = (bool?)this.TimeActivity.Cache.GetValueOriginal<PMTimeActivity.trackTime>(tAct) ?? false;
					if (origTrackTime != true)
						return ActivityStatusListAttribute.Open;
				}

				if (row.IsLocked == true)
					return ActivityStatusListAttribute.Completed;

				return status;
			}
		}

		protected virtual void PMTimeActivity_ProjectID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			PMTimeActivity row = (PMTimeActivity)e.Row;
			if (row == null) return;

			if (e.NewValue != null && e.NewValue is int)
			{
				PMProject proj = PXSelect<PMProject>.Search<PMProject.contractID>(sender.Graph, e.NewValue);
				if (proj != null)
				{
					if (proj.IsCompleted == true)
					{
						var ex = new PXSetPropertyException(PM.Messages.ProjectIsCompleted);
						ex.ErrorValue = proj.ContractCD;
						throw ex;
					}
					if (proj.IsCancelled == true)
					{
						var ex = new PXSetPropertyException(PM.Messages.ProjectIsCanceled);
						ex.ErrorValue = proj.ContractCD; ;
						throw ex;
					}
					if (proj.Status == CT.Contract.status.Expired)
					{
						var ex = new PXSetPropertyException(PM.Messages.ProjectIsSuspended);
						ex.ErrorValue = proj.ContractCD; ;
						throw ex;
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<PMTimeActivity, PMTimeActivity.ownerID> e)
		{
			e.Cache.SetDefaultExt<PMTimeActivity.labourItemID>(e.Row);
		}
		protected virtual void _(Events.FieldUpdated<PMTimeActivity, PMTimeActivity.costCodeID> e)
		{
			e.Cache.SetDefaultExt<PMTimeActivity.workCodeID>(e.Row);
		}
		protected virtual void _(Events.FieldUpdated<PMTimeActivity, PMTimeActivity.projectID> e)
		{
			e.Cache.SetDefaultExt<PMTimeActivity.unionID>(e.Row);
			e.Cache.SetDefaultExt<PMTimeActivity.certifiedJob>(e.Row);
			e.Cache.SetDefaultExt<PMTimeActivity.labourItemID>(e.Row);
		}

		protected virtual void _(Events.FieldDefaulting<PMTimeActivity, PMTimeActivity.costCodeID> e)
		{
			if (CostCodeAttribute.UseCostCode())
			{
				e.NewValue = CostCodeAttribute.DefaultCostCode;
			}
		}

		protected virtual void _(Events.RowInserted<PMTimeActivity> e)
		{
			EmployeeActivitiesEntry.UpdateReportedInTimeZoneIDIfNeeded(e.Cache, e.Row, null, e.Row.Date);
		}

		protected virtual void _(Events.RowUpdated<PMTimeActivity> e)
		{
			EmployeeActivitiesEntry.UpdateReportedInTimeZoneIDIfNeeded(e.Cache, e.Row, e.OldRow.Date, e.Row.Date);
		}

		#endregion

		#region Public Methods

		public virtual int? GetDefaultLaborItem(int? employeeID, string earningType, int? projectID)
		{
			if (employeeID == null)
				return null;

			int? result = null;

			if (ProjectDefaultAttribute.IsProject(this, projectID))
			{
				result = EPContractRate.GetProjectLaborClassID(this, projectID.Value, employeeID.Value, earningType);
			}

			if (result == null)
			{
				result = EPEmployeeClassLaborMatrix.GetLaborClassID(this, employeeID, earningType);
			}

			if (result == null)
			{
				EPEmployee employee = PXSelect<EPEmployee, Where<EPEmployee.bAccountID, Equal<Current<EPTimeCard.employeeID>>>>.Select(this);
				if (employee != null)
				{
					result = employee.LabourItemID;
				}
			}

			return result;
		}

		public override void CompleteRow(CRActivity row)
		{
			CompleteActivity(row);
		}

		public static TimeSpan CalculateOvertime(PXGraph graph, PMTimeActivity act, DateTime start, DateTime end)
		{
			var calendarId = GetCalendarID(graph, act);
			return calendarId == null ? new TimeSpan() : CalendarHelper.CalculateOvertime(graph, start, end, calendarId);
		}

		public static string GetCalendarID(PXGraph graph, PMTimeActivity act)
		{
			var projectCalendar = act.ProjectID.
				With(_ => (CT.Contract)PXSelect<CT.Contract,
					Where<CT.Contract.contractID, Equal<Required<CT.Contract.contractID>>>>.
				Select(graph, _.Value)).
				With(_ => _.CalendarID);
			if (projectCalendar != null) return projectCalendar;

			var projectTaskCalendar = act.ProjectTaskID.
				With(_ => (PXResult<Location, PM.PMTask>)PXSelectJoin<Location,
					InnerJoin<PM.PMTask, On<PM.PMTask.customerID, Equal<Location.bAccountID>, And<PM.PMTask.locationID, Equal<Location.locationID>>>>,
					Where<PM.PMTask.taskID, Equal<Required<PM.PMTask.taskID>>>>.
				Select(graph, _.Value)).
				With(_ => ((Location)_).CCalendarID);
			if (projectTaskCalendar != null) return projectTaskCalendar;

			var caseLocationCalendar = act.RefNoteID.
				With(_ => (PXResult<Location, CRCase>)PXSelectJoin<Location,
					InnerJoin<CRCase, 
						On<CRCase.customerID, Equal<Location.bAccountID>, 
						And<CRCase.locationID, Equal<Location.locationID>>>, 
					InnerJoin<CRActivityLink,
						On<CRActivityLink.refNoteID, Equal<CRCase.noteID>>>>,
					Where<CRActivityLink.noteID, Equal<Required<PMTimeActivity.refNoteID>>>>.
				Select(graph, _.Value)).
				With(_ => ((Location)_).CCalendarID);
			if (caseLocationCalendar != null) return caseLocationCalendar;

			var employeeCalendar = act.OwnerID.
				With(_ => (EPEmployee)PXSelect<EPEmployee,
					Where<EPEmployee.defContactID, Equal<Required<PMTimeActivity.ownerID>>>>.
				Select(graph, _.Value)).
				With(_ => _.CalendarID);
			if (employeeCalendar != null) return employeeCalendar;

			return null;
		}

		public static DateTime? GetNextActivityStartDate<Activity>(PXGraph graph, PXResultset<Activity> res, PMTimeActivity row, int? fromWeekId, int? tillWeekId, PXCache tempDataCache, Type tempDataField)
			where Activity : PMTimeActivity, new()
		{
			DateTime? date;
			if (fromWeekId != null || tillWeekId != null)
				date = PXWeekSelector2Attribute.GetWeekStartDate(graph, (int)(fromWeekId ?? tillWeekId));
			else
				date = graph.Accessinfo.BusinessDate.GetValueOrDefault(DateTime.Now).Date;

			EPEmployee employee = PXSelect<EPEmployee, Where<EPEmployee.defContactID, Equal<Required<PMTimeActivity.ownerID>>>>.Select(graph, row.OwnerID);
			EPEmployeeClass employeeClass = PXSelect<EPEmployeeClass, Where<EPEmployeeClass.vendorClassID, Equal<Required<EPEmployee.vendorClassID>>>>.Select(graph, employee != null ? employee.VendorClassID : null);
			var calendarId = CRActivityMaint.GetCalendarID(graph, row);

			if (employeeClass != null && EPEmployeeClass.defaultDateInActivity.LastDay == employeeClass.DefaultDateInActivity)
			{
				DateTime? val = tempDataCache.GetValue(tempDataCache.Current, tempDataField.Name) as DateTime?;
				if (val != null)
				{
					int week = PXWeekSelector2Attribute.GetWeekID(graph, (DateTime)val);
					if ((fromWeekId == null || week >= fromWeekId) && (tillWeekId == null || tillWeekId >= week))
						date = val;
				}
			}
			else
			{
				DateTime weekDate = (DateTime)date;
				DateTime? newDate = null;
				var resList = res?.ToList();
				date = resList != null && resList.Count > 0 ? resList.Max(_ => ((Activity)_).Date) : null ?? date;
				for (int curentWeek = PXWeekSelector2Attribute.GetWeekID(graph, weekDate); tillWeekId == null || curentWeek <= tillWeekId; curentWeek = PXWeekSelector2Attribute.GetWeekID(graph, weekDate))
				{
					PXWeekSelector2Attribute.WeekInfo week1 = PXWeekSelector2Attribute.GetWeekInfo(graph,
						PXWeekSelector2Attribute.GetWeekID(graph, weekDate));
					foreach (KeyValuePair<DayOfWeek, PXWeekSelector2Attribute.DayInfo> pair in week1.Days.OrderBy(_ => _.Value.Date))
					{
						if (pair.Value.Date >= date &&
							(CalendarHelper.IsWorkDay(graph, calendarId, (DateTime)pair.Value.Date) ||
							 string.IsNullOrEmpty(calendarId) && pair.Key != DayOfWeek.Saturday && pair.Key != DayOfWeek.Sunday))
						{
							newDate = (DateTime)pair.Value.Date;
							break;
						}
						weekDate = weekDate.AddDays(1D);
					}
					if (newDate != null)
					{
						date = ((DateTime)newDate).Date;
						break;
					}
				}
			}

			if (!string.IsNullOrEmpty(calendarId) && date != null)
			{
				DateTime startDate;
				DateTime endDate;
				CalendarHelper.CalculateStartEndTime(graph, calendarId, (DateTime)date, out startDate, out endDate);
				date = startDate;
			}

			return date;
		}

		[Serializable]
		[PXHidden]
		public class EPTempData : PXBqlTable, IBqlTable
		{
			#region LastEnteredDate
			public abstract class lastEnteredDate : PX.Data.BQL.BqlDateTime.Field<lastEnteredDate> { }
			protected DateTime? _LastEnteredDate;
			[PXDate]
			public virtual DateTime? LastEnteredDate
			{
				get
				{
					return this._LastEnteredDate;
				}
				set
				{
					this._LastEnteredDate = value;
				}
			}
			#endregion

		}

		#endregion

		#region Private Methods

		private void CompleteActivity(CRActivity activity)
		{
			string origStatus = (string) Activities.Cache.GetValueOriginal<CRActivity.uistatus>(activity) ?? ActivityStatusListAttribute.Open;

			var timeAct = TimeActivity.Current;

			PMActiveLaborItemAttribute.VerifyLaborItem<PMTimeActivity.labourItemID>(TimeActivity.Cache, timeAct);

			if (activity == null ||
				origStatus == ActivityStatusListAttribute.Completed ||
				origStatus == ActivityStatusListAttribute.Canceled)
			{
				return;
			}

			activity.UIStatus = ActivityStatusListAttribute.Completed;
			Activities.Cache.Update(activity);

			if (timeAct != null)
			{
				timeAct.ApprovalStatus = ActivityStatusListAttribute.Completed;
				TimeActivity.Cache.Update(timeAct);
			}

			Actions.PressSave();
		}

		private EPSetup EPSetupCurrent
		{
			get
			{
				var res = (EPSetup)PXSelect<EPSetup>.
					SelectWindowed(this, 0, 1);
				return res ?? EmptyEpSetup;
			}
		}


		#endregion
	}
}
