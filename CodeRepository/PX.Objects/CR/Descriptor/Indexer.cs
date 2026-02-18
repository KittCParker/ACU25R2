using PX.Api;
using PX.Common;
using PX.Common.Collection;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Data.SQLTree;
using PX.Metadata;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.IN.Matrix.Attributes;
using PX.Objects.PM;
using PX.SM;
using PX.SP;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Web.Compilation;

namespace PX.Objects.CR
{
	#region PMTimeActivityList

	public class PMTimeActivityList<TMasterActivity> : PXSelectBase<PMTimeActivity>
		where TMasterActivity : CRActivity, new()
	{
		#region Constants

		private static readonly EPSetup EmptyEpSetup = new EPSetup();

		#endregion


		#region Ctor

		public PMTimeActivityList(PXGraph graph)
		{
			_Graph = graph;

			graph.RowSelected.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowSelected);
			graph.RowDeleting.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowDeleting);
			graph.RowInserted.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowInserted);
			graph.RowInserting.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowInserting);
			graph.RowPersisting.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowPersisting);
			graph.RowUpdated.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowUpdated);
			graph.RowPersisted.AddHandler(typeof(PMTimeActivity), PMTimeActivity_RowPersisted);

			graph.FieldUpdated.AddHandler(typeof(PMTimeActivity), typeof(PMTimeActivity.timeSpent).Name, PMTimeActivity_TimeSpent_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(PMTimeActivity), typeof(PMTimeActivity.trackTime).Name, PMTimeActivity_TrackTime_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(PMTimeActivity), typeof(PMTimeActivity.approvalStatus).Name, PMTimeActivity_ApprovalStatus_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(PMTimeActivity), typeof(PMTimeActivity.projectTaskID).Name, PMTimeActivity_projectTaskID_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(PMTimeActivity), typeof(PMTimeActivity.labourItemID).Name, PMTimeActivity_labourItemID_FieldUpdated);


			graph.RowInserted.AddHandler<TMasterActivity>(Master_RowInserted);
			graph.RowPersisting.AddHandler<TMasterActivity>(Master_RowPersisting);

			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.type).Name, Master_Type_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.ownerID).Name, Master_OwnerID_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.startDate).Name, Master_StartDate_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.subject).Name, Master_Subject_FieldUpdated);
			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.parentNoteID).Name, Master_ParentNoteID_FieldUpdated);

			View = new PXView(graph, false, GenerateOriginalCommand());
			ApprovalStatusAttribute.SetRestictedMode<PMTimeActivity.approvalStatus>(View.Cache, true);
		}

		#endregion

		public static BqlCommand GenerateOriginalCommand()
		{
			var createdDateTimeField = typeof(PMTimeActivity).GetNestedType(typeof(PMTimeActivity.createdDateTime).Name);
			var noteIDField = typeof(TMasterActivity).GetNestedType(typeof(CRActivity.noteID).Name);

			return BqlCommand.CreateInstance(
				typeof(Select<,,>),
					typeof(PMTimeActivity),
				typeof(Where<,,>),
					typeof(PMTimeActivity.refNoteID), typeof(Equal<>), typeof(Current<>), noteIDField,
				typeof(And<PMTimeActivity.isCorrected, Equal<False>>),
				typeof(OrderBy<>),
					typeof(Desc<>), createdDateTimeField);
		}
		public new virtual PMTimeActivity SelectSingle(params object[] parameters)
		{
			using (new PXReadInsertedDeletedScope())
			{
				return (View.Cache.Current = View.SelectSingle(parameters)) as PMTimeActivity;
			}
		}

		#region Event Handlers

		protected virtual void Master_RowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			using (var s = new ReadOnlyScope(MainCache))
			{
				this.Current = (PMTimeActivity)MainCache.Insert();
				this.Current.ApprovalStatus = ActivityStatusListAttribute.Open;
			}
		}
		protected virtual void Master_RowPersisting(PXCache cache, PXRowPersistingEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			PMTimeActivity timeActivity = (PMTimeActivity)Current;
			if (row == null || timeActivity == null) return;

			if (timeActivity.TrackTime != true && e.Operation != PXDBOperation.Delete)
			{
				if (row.ClassID != CRActivityClass.Email)
				{
					var status = row.ClassID != CRActivityClass.Event && row.ClassID != CRActivityClass.Task
						? ActivityStatusAttribute.Completed
						: row.UIStatus;

					var originalStatus = cache.GetValueOriginal<CRActivity.uistatus>(row) as string;
					if (status != originalStatus)
					{
						cache.SetValueExt<CRActivity.uistatus>(row, status);
						if (row.ClassID == CRActivityClass.Activity)
							cache.SetValue<CRActivity.completedDate>(row, row.StartDate);
						cache.RaiseRowUpdated(row, row);
					}
				}
			}
		}

		protected virtual void Master_Type_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			PMTimeActivity timeActivity = (PMTimeActivity)(Current ?? MainCache.Insert());
			if (row == null || timeActivity == null) return;

			bool trackTime = (bool?)PXFormulaAttribute.Evaluate<PMTimeActivity.trackTime>(MainCache, timeActivity) ?? false;

			if (trackTime.Equals(timeActivity.TrackTime) == false)
			{
				timeActivity.TrackTime = trackTime;
			MainCache.Update(timeActivity);
		}
		}

		protected virtual void Master_OwnerID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			PMTimeActivity timeActivity = (PMTimeActivity)Current;
			if (row == null || timeActivity == null) return;

			MainCache.SetValue<PMTimeActivity.ownerID>(timeActivity, row.OwnerID);
			MainCache.MarkUpdated(timeActivity);
		}

		protected virtual void Master_StartDate_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			PMTimeActivity timeActivity = (PMTimeActivity)Current;
			if (row == null || timeActivity == null) return;

			timeActivity.Date = (DateTime?)PXFormulaAttribute.Evaluate<PMTimeActivity.date>(MainCache, timeActivity);
			MainCache.SetDefaultExt<PMTimeActivity.weekID>(timeActivity);
			MainCache.Update(timeActivity);
		}

		protected virtual void Master_Subject_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			PMTimeActivity timeActivity = (PMTimeActivity)Current;
			if (timeActivity == null) return;

			MainCache.MarkUpdated(timeActivity);
		}

		protected virtual void Master_ParentNoteID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			PMTimeActivity timeActivity = (PMTimeActivity)Current;
			if (row == null || timeActivity == null) return;

			var item = (PXResult<CRActivity, PMTimeActivity>)
				PXSelectJoin<CRActivity,
					InnerJoin<PMTimeActivity,
						On<PMTimeActivity.isCorrected, Equal<False>,
						And<CRActivity.noteID, Equal<PMTimeActivity.refNoteID>>>>,
					Where<CRActivity.noteID, Equal<Required<CRActivity.noteID>>>>
					.Select(_Graph, row.ParentNoteID);

			CRActivity parent = item;
			PMTimeActivity timeParent = item;
			if (timeParent != null)
			{
				timeActivity.ProjectID = timeParent.ProjectID;
				timeActivity.ProjectTaskID = timeParent.ProjectTaskID;
			}

			timeActivity.ParentTaskNoteID =
				parent != null && parent.ClassID == CRActivityClass.Task
					? parent.NoteID
					: null;

			MainCache.Update(timeActivity);
		}

		protected virtual void PMTimeActivity_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			PMTimeActivity row = (PMTimeActivity)e.Row;
			TMasterActivity masterAct = (TMasterActivity)MasterCache.Current;
			PXUIFieldAttribute.SetDisplayName<PMTimeActivity.approvalStatus>(cache, Data.EP.Messages.Status);

			if (row == null || masterAct == null) return;

			// TimeActivity
			bool wasUsed = !string.IsNullOrEmpty(row.TimeCardCD) || row.Billed == true;

			string origTimeStatus;

			if (masterAct.ClassID == CRActivityClass.Task || masterAct.ClassID == CRActivityClass.Event)
			{
				origTimeStatus =
					(string)MasterCache.GetValueOriginal<CRActivity.uistatus>(masterAct)
					?? ActivityStatusListAttribute.Open;
			}
			else
			{
				origTimeStatus =
					(string)cache.GetValueOriginal<PMTimeActivity.approvalStatus>(row)
					?? ActivityStatusListAttribute.Open;
			}

			if (origTimeStatus == ActivityStatusListAttribute.Open)
			{
				PXUIFieldAttribute.SetEnabled(cache, row, true);

				PXUIFieldAttribute.SetEnabled<PMTimeActivity.timeBillable>(cache, row, !wasUsed && row?.IsBillable == true);
				PXUIFieldAttribute.SetEnabled<PMTimeActivity.overtimeBillable>(cache, row, !wasUsed && row?.IsBillable == true);
				PXUIFieldAttribute.SetEnabled<PMTimeActivity.projectID>(cache, row, !wasUsed);
				PXUIFieldAttribute.SetEnabled<PMTimeActivity.projectTaskID>(cache, row, !wasUsed);
				PXUIFieldAttribute.SetEnabled<PMTimeActivity.trackTime>(cache, row, !wasUsed);
			}
			else
			{
				PXUIFieldAttribute.SetEnabled(cache, row, false);
			}

			PXUIFieldAttribute.SetEnabled<PMTimeActivity.approvalStatus>(cache, row, row.TrackTime == true && !wasUsed && row.Released != true);
			PXUIFieldAttribute.SetEnabled<PMTimeActivity.released>(cache, row, false);

			if (row.Released == true && row.ARRefNbr == null)
			{
				CRCase crCase = PXSelect<CRCase,
					Where<CRCase.noteID, Equal<Required<CRActivity.refNoteID>>>>.Select(_Graph, masterAct.RefNoteID);

				if (crCase != null && crCase.ARRefNbr != null)
				{
					ARInvoice invoice = (ARInvoice)PXSelectorAttribute.Select<CRCase.aRRefNbr>(_Graph.Caches<CRCase>(), crCase);
					row.ARRefNbr = invoice.RefNbr;
					row.ARDocType = invoice.DocType;
				}
				if (row.ARRefNbr == null)
				{
					PMTran pmTran = PXSelect<PMTran,
						Where<PMTran.origRefID, Equal<Required<CRActivity.noteID>>>>.Select(_Graph, masterAct.NoteID);

					if (pmTran != null)
					{
						row.ARDocType = pmTran.ARTranType;
						row.ARRefNbr = pmTran.ARRefNbr;
					}
				}
			}
		}

		protected virtual void PMTimeActivity_RowDeleting(PXCache cache, PXRowDeletingEventArgs e)
		{
			var row = (PMTimeActivity)e.Row;
			if (row == null) return;

			if (!string.IsNullOrEmpty(row.TimeCardCD) || row.Billed == true)
				throw new PXException(EP.Messages.ActivityIsBilled);
		}

		protected virtual void PMTimeActivity_RowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			row.RefNoteID = activity.NoteID;
			row.OwnerID = activity.OwnerID;
			cache.RaiseFieldUpdated<PMTimeActivity.approvalStatus>(row, null);
			cache.RaiseFieldUpdated<PMTimeActivity.ownerID>(row, null);
			if (activity.ParentNoteID != null)
			{
				var item = (PXResult<CRActivity, PMTimeActivity>)
					PXSelectJoin<CRActivity,
						InnerJoin<PMTimeActivity,
							On<PMTimeActivity.isCorrected, Equal<False>,
							And<CRActivity.noteID, Equal<PMTimeActivity.refNoteID>>>>,
						Where<CRActivity.noteID, Equal<Required<CRActivity.noteID>>>>
						.Select(_Graph, activity.ParentNoteID);

				CRActivity parent = item;
				PMTimeActivity timeParent = item;

				if (timeParent != null && timeParent.RefNoteID != null &&
					(timeParent.ProjectID != null || timeParent.ProjectTaskID != null) &&
					(row.ProjectID == null || ProjectDefaultAttribute.IsNonProject(row.ProjectID)))
				{
					row.ProjectID = timeParent.ProjectID;
					row.ProjectTaskID = timeParent.ProjectTaskID;
					row.CostCodeID = timeParent.CostCodeID;

					cache.RaiseFieldUpdated<PMTimeActivity.projectTaskID>(row, null);
				}

				row.ParentTaskNoteID =
					parent != null && parent.ClassID == CRActivityClass.Task
						? parent.NoteID
						: null;
			}
		}

		protected virtual void PMTimeActivity_RowInserting(PXCache cache, PXRowInsertingEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			if (row == null) return;

			if ((cache.Inserted.GetEnumerator() is IEnumerator insEnum) && insEnum.MoveNext())
			{
				cache.SetStatus(insEnum.Current, PXEntryStatus.Held);
			}
			else if ((cache.Updated.GetEnumerator() is IEnumerator updEnum) && updEnum.MoveNext())
			{
				cache.SetStatus(updEnum.Current, PXEntryStatus.Held);
			}
			else if ((cache.Deleted.GetEnumerator() is IEnumerator delEnum) && delEnum.MoveNext())
			{
				row.NoteID = ((PMTimeActivity)delEnum.Current).NoteID;
			}
		}

		protected virtual void PMTimeActivity_RowPersisting(PXCache cache, PXRowPersistingEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			cache.SetValue<PMTimeActivity.summary>(row, activity.Subject);

			if (row.NoteID == row.RefNoteID)
			{
				cache.SetValue<PMTimeActivity.noteID>(row, SequentialGuid.Generate());
				cache.Normalize();
			}

			if (activity.ClassID == CRActivityClass.Task || activity.ClassID == CRActivityClass.Event)
				cache.SetValue<PMTimeActivity.trackTime>(row, false);

			row.NeedToBeDeleted = (bool?)PXFormulaAttribute.Evaluate<PMTimeActivity.needToBeDeleted>(cache, row);

			if (row.NeedToBeDeleted == true && e.Operation != PXDBOperation.Delete)
			{
				e.Cancel = true;
			}
			else
			{
				if (row.TrackTime != true)
				{
					if (activity.UIStatus == ActivityStatusListAttribute.Completed)
						row.ApprovalStatus = ActivityStatusListAttribute.Completed;
					else if (activity.UIStatus == ActivityStatusListAttribute.Canceled)
						row.ApprovalStatus = ActivityStatusListAttribute.Canceled;
					else
						row.ApprovalStatus = ActivityStatusListAttribute.Open;
				}
				else
					if (row.ApprovalStatus == ActivityStatusListAttribute.Completed &&
						row.ApproverID != null)
					row.ApprovalStatus = ActivityStatusListAttribute.PendingApproval;
			}
		}

		protected virtual void PMTimeActivity_RowPersisted(PXCache cache, PXRowPersistedEventArgs e)
		{
			PMTimeActivity row = (PMTimeActivity)e.Row;
			if (row == null) return;

			if (e.TranStatus == PXTranStatus.Open && e.Operation == PXDBOperation.Delete)
			{
				// Acuminator disable once PX1043 SavingChangesInEventHandlers [Justification]
				PXDatabase.Update<PMTimeActivity>(
					new PXDataFieldAssign<PMTimeActivity.projectID>(PXDbType.Int, PM.ProjectDefaultAttribute.NonProject()),
					new PXDataFieldAssign<PMTimeActivity.projectTaskID>(PXDbType.Int, null),
					new PXDataFieldRestrict<PMTimeActivity.noteID>(PXDbType.UniqueIdentifier, row.NoteID));
			}
		}

		protected virtual void PMTimeActivity_RowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			if (row == null || _Graph.IsContractBasedAPI) return;

			var isInDB = cache.GetValueOriginal<PMTimeActivity.noteID>(row) != null;

			row.NeedToBeDeleted = (bool?)PXFormulaAttribute.Evaluate<PMTimeActivity.needToBeDeleted>(cache, row);

			if (row.NeedToBeDeleted == true)
			{
				if (!isInDB)
					cache.SetStatus(row, PXEntryStatus.Held);
				else
					cache.SetStatus(row, PXEntryStatus.Deleted);

				this.StoreCached(new PXCommandKey(new object[] { row.RefNoteID }, null, null, null, 0, 1, null, false, null), new List<object> { row });
			}
			else if (cache.GetStatus(row) == PXEntryStatus.Updated && !isInDB)
			{
				// means "is not in DB", so move from updated to inserted
				cache.SetStatus(row, PXEntryStatus.Inserted);
			}
		}

		protected virtual void PMTimeActivity_ApprovalStatus_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			TMasterActivity master = (TMasterActivity)MasterCache.Current;
			if (row == null || master == null) return;
			if (row.TrackTime == true && master.IsLocked != true && master.UIStatus != ActivityStatusListAttribute.Draft)
			{
				TMasterActivity activity = (TMasterActivity)MasterCache.CreateCopy(master);
				switch (row.ApprovalStatus)
				{
					case ActivityStatusListAttribute.Open:
						activity.UIStatus = ActivityStatusListAttribute.Open;
						break;
					case ActivityStatusListAttribute.Canceled:
						activity.UIStatus = ActivityStatusListAttribute.Canceled;
						break;
					default:
						activity.UIStatus = ActivityStatusListAttribute.Completed;
						break;
				}
				if (master.UIStatus != activity.UIStatus)
					MasterCache.Update(activity);
			}
		}
		protected virtual void PMTimeActivity_TimeSpent_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			if (activity.StartDate != null)
			{
				MasterCache.SetValue(activity, typeof(CRActivity.endDate).Name, row.TimeSpent != null
					? (DateTime?)((DateTime)activity.StartDate).AddMinutes((int)row.TimeSpent)
					: null);
			}
		}

		protected virtual void PMTimeActivity_TrackTime_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as PMTimeActivity;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			if (row.TrackTime != true)
			{
				cache.SetValue<PMTimeActivity.timeSpent>(row, 0);
				cache.SetValue<PMTimeActivity.timeBillable>(row, 0);
				cache.SetValue<PMTimeActivity.overtimeSpent>(row, 0);
				cache.SetValue<PMTimeActivity.overtimeBillable>(row, 0);
				cache.SetValue<PMTimeActivity.approvalStatus>(row, ActivityStatusAttribute.Completed);
				MasterCache.SetValue<CRActivity.uistatus>(activity, ActivityStatusAttribute.Completed);
				if (activity.ClassID == CRActivityClass.Activity)
					MasterCache.SetValue<CRActivity.completedDate>(activity, activity.StartDate);
			}
		}

		protected virtual void PMTimeActivity_projectTaskID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			cache.SetDefaultExt<PMTimeActivity.costCodeID>(e.Row);
		}

		protected virtual void PMTimeActivity_labourItemID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			cache.SetDefaultExt<PMTimeActivity.costCodeID>(e.Row);
		}

		#endregion

		private PXCache MainCache
		{
			get { return _Graph.Caches[typeof(PMTimeActivity)]; }
		}

		private PXCache MasterCache
		{
			get { return _Graph.Caches[typeof(TMasterActivity)]; }
		}

		public new PMTimeActivity Current
		{
			get { return (PMTimeActivity)View.Cache.Current; }
			set { View.Cache.Current = value; }
		}
	}

	#endregion

	#region CRReminderList

	public class CRReminderList<TMasterActivity> : PXSelectBase
		where TMasterActivity : CRActivity, new()
	{
		#region Ctor

		public CRReminderList(PXGraph graph)
		{
			_Graph = graph;

			View = new PXView(graph, false, GenerateOriginalCommand());

			graph.RowInserted.AddHandler<TMasterActivity>(Master_RowInserted);

			graph.FieldUpdated.AddHandler(typeof(TMasterActivity), typeof(CRActivity.ownerID).Name, Master_OwnerID_FieldUpdated);

			graph.RowSelected.AddHandler<CRReminder>(CRReminder_RowSelected);
			graph.RowInserting.AddHandler<CRReminder>(CRReminder_RowInserting);
			graph.RowInserted.AddHandler<CRReminder>(CRReminder_RowInserted);
			graph.RowPersisting.AddHandler<CRReminder>(CRReminder_RowPersisting);
			graph.RowUpdated.AddHandler<CRReminder>(CRReminder_RowUpdated);

			graph.FieldUpdated.AddHandler<CRReminder.isReminderOn>(CRReminder_IsReminderOn_FieldUpdated);

			PXUIFieldAttribute.SetEnabled<CRReminder.reminderDate>(MainCache, null, false);

			graph.EnsureCachePersistence(typeof(CRReminder));
		}

		public virtual object SelectSingle(params object[] parameters)
		{
			return View.SelectSingle(parameters);
		}

		#endregion

		protected virtual void Master_RowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			using (var r = new ReadOnlyScope(MainCache))
				this.Current = (CRReminder)MainCache.Insert();
		}

		protected virtual void Master_OwnerID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as TMasterActivity;
			CRReminder reminder = (CRReminder)Current;
			if (row == null || reminder == null) return;

			reminder.Owner = row.OwnerID;
			MainCache.Update(reminder);
		}

		protected virtual void CRReminder_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			var row = e.Row as CRReminder;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			if ((string)MasterCache.GetValueOriginal(activity, typeof(CRActivity.uistatus).Name) != ActivityStatusAttribute.Completed)
			{
				PXUIFieldAttribute.SetEnabled<CRReminder.reminderDate>(cache, row, row.IsReminderOn == true);
				PXUIFieldAttribute.SetVisible<CRReminder.remindAt>(cache, row, row.IsReminderOn == true);
				return;
			}

			PXUIFieldAttribute.SetEnabled(cache, row, false);
		}

		protected virtual void CRReminder_RowInserting(PXCache cache, PXRowInsertingEventArgs e)
		{
			var row = e.Row as CRReminder;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			var delEnum = cache.Deleted.GetEnumerator();
			if (delEnum.MoveNext())
			{
				row.NoteID = ((CRReminder)delEnum.Current).NoteID;
			}
		}

		protected virtual void CRReminder_RowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			var row = e.Row as CRReminder;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			row.RefNoteID = activity.NoteID;
			row.Owner = activity.OwnerID;
		}

		protected virtual void CRReminder_RowPersisting(PXCache cache, PXRowPersistingEventArgs e)
		{
			var row = e.Row as CRReminder;
			if (row == null) return;



			if (row.IsReminderOn != true && e.Operation != PXDBOperation.Delete)
			{
				e.Cancel = true;
			}

			if (row.IsReminderOn == true && row.ReminderDate == null)
			{
				var reminderDateDisplayName = PXUIFieldAttribute.GetDisplayName<CRReminder.reminderDate>(MainCache);
				var exception = new PXSetPropertyException(ErrorMessages.FieldIsEmpty, reminderDateDisplayName);
				if (MainCache.RaiseExceptionHandling<CRReminder.reminderDate>(row, null, exception))
				{
					throw new PXRowPersistingException(typeof(CRReminder.reminderDate).Name, null, ErrorMessages.FieldIsEmpty, reminderDateDisplayName);
				}
			}
		}

		protected virtual void CRReminder_RowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
		{
			var row = e.Row as CRReminder;
			if (row == null) return;

			var isInDB = cache.GetValueOriginal<CRReminder.noteID>(row) != null;

			if (row.IsReminderOn != true)
			{
				if (!isInDB)
					cache.SetStatus(row, PXEntryStatus.InsertedDeleted);
				else
					cache.SetStatus(row, PXEntryStatus.Deleted);
			}
			else if (cache.GetStatus(row) == PXEntryStatus.Updated && !isInDB)
			{
				// means "is not in DB", so move from updated to inserted
				cache.SetStatus(row, PXEntryStatus.Inserted);
			}
		}

		protected virtual void CRReminder_IsReminderOn_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row as CRReminder;
			TMasterActivity activity = (TMasterActivity)MasterCache.Current;
			if (row == null || activity == null) return;

			if (activity.ClassID == CRActivityClass.Task)
			{
				if (row.IsReminderOn == true)
				{
					cache.SetValue<CRReminder.reminderDate>(row,
							row.ReminderDate
								?? activity.StartDate?.AddMinutes(15)
								?? row.LastModifiedDateTime?.AddMinutes(15)
								?? PXTimeZoneInfo.Now.AddMinutes(15)
						);
				}
			}

			if (activity.ClassID == CRActivityClass.Event)
			{
				if (row.IsReminderOn == true)
				{
					cache.SetValue<CRReminder.reminderDate>(row, row.ReminderDate ?? activity.StartDate?.AddMinutes(-15) ?? row.LastModifiedDateTime?.AddMinutes(15));
				}
			}
		}

		public static BqlCommand GenerateOriginalCommand()
		{
			var createdDateTimeField = typeof(CRReminder).GetNestedType(typeof(CRReminder.createdDateTime).Name);
			var noteIDField = typeof(TMasterActivity).GetNestedType(typeof(CRActivity.noteID).Name);

			return BqlCommand.CreateInstance(
				typeof(Select<,,>),
					typeof(CRReminder),
				typeof(Where<,>),
					typeof(CRReminder.refNoteID), typeof(Equal<>), typeof(Current<>), noteIDField,
				typeof(OrderBy<>),
					typeof(Desc<>), createdDateTimeField);
		}

		private PXCache MainCache
		{
			get { return _Graph.Caches[typeof(CRReminder)]; }
		}

		private PXCache MasterCache
		{
			get { return _Graph.Caches[typeof(TMasterActivity)]; }
		}

		public CRReminder Current
		{
			get { return (CRReminder)View.Cache.Current; }
			set { View.Cache.Current = value; }
		}
	}

	#endregion

	#region CRNotificationSetupList

	// used for module-level mailings
	public class CRNotificationSetupList<Table> : PXSelectOrderBy<Table, OrderBy<Asc<NotificationSetup.notificationCD, Asc<NotificationSetup.nBranchID>>>>
		where Table : NotificationSetup, new()
	{
		public CRNotificationSetupList(PXGraph graph)
			: base(graph)
		{
			graph.Views.Caches.Add(typeof(NotificationSource));
			graph.Views.Caches.Add(typeof(NotificationRecipient));
			graph.RowDeleted.AddHandler(typeof(Table), OnRowDeleted);
			graph.RowPersisting.AddHandler(typeof(Table), OnRowPersisting);
		}

		protected virtual void OnRowDeleted(PXCache cache, PXRowDeletedEventArgs e)
		{
			NotificationSetup row = (NotificationSetup)e.Row;

			PXCache source = cache.Graph.Caches[typeof(NotificationSource)];
			foreach (NotificationSource item in
				PXSelect<NotificationSource,
			Where<NotificationSource.setupID, Equal<Required<NotificationSource.setupID>>>>.Select(cache.Graph, row.SetupID))
			{
				source.Delete(item);
			}

			PXCache recipient = cache.Graph.Caches[typeof(NotificationRecipient)];
			foreach (NotificationRecipient item in
				PXSelect<NotificationRecipient,
			Where<NotificationRecipient.setupID, Equal<Required<NotificationRecipient.setupID>>>>.Select(cache.Graph, row.SetupID))
			{
				recipient.Delete(item);
			}
		}

		protected virtual void OnRowPersisting(PXCache cache, PXRowPersistingEventArgs e)
		{
			NotificationSetup row = (NotificationSetup)e.Row;
			if (row != null && row.NotificationCD == null)
			{
				cache.RaiseExceptionHandling<NotificationSetup.notificationCD>(e.Row, row.NotificationCD,
					new PXSetPropertyException(PXMessages.LocalizeFormatNoPrefix(Messages.EmptyValueErrorFormat, PXUIFieldAttribute.GetDisplayName<NotificationSetup.notificationCD>(cache)),
						PXErrorLevel.RowError, typeof(NotificationSetup.notificationCD).Name));
			}
		}

	}

	#endregion

	#region CRClassNotificationSourceList

	// used for class-level mailings
	public class CRClassNotificationSourceList<ClassID, SourceCD> : PXSelect<NotificationSource>
		where ClassID : IBqlField
		where SourceCD : IConstant<string>, IBqlOperand
	{
		private PXView setupNotifications;

		public CRClassNotificationSourceList(PXGraph graph)
			: base(graph)
		{
			this.View = new PXView(graph, false, BqlTemplate.OfCommand<
					SelectFrom<
						NotificationSource>
					.InnerJoin<NotificationSetup>
						.On<NotificationSetup.setupID.IsEqual<NotificationSource.setupID>
						.And<NotificationSetup.sourceCD.IsEqual<BqlPlaceholder.S.AsField>>>
					.Where<
						NotificationSource.classID.IsEqual<BqlPlaceholder.C.AsField.AsOptional>>
					.OrderBy<
						NotificationSetup.notificationCD.Asc>>
				.Replace<BqlPlaceholder.S>(typeof(SourceCD))
				.Replace<BqlPlaceholder.C>(typeof(ClassID))
				.ToCommand());

			this.setupNotifications =
				new PXView(graph, false,
				BqlCommand.CreateInstance(
				BqlCommand.Compose(typeof(Select<,>), typeof(NotificationSetup),
				typeof(Where<,>), typeof(NotificationSetup.sourceCD), typeof(Equal<>), typeof(SourceCD))));

			graph.RowInserted.AddHandler(BqlCommand.GetItemType(typeof(ClassID)), OnClassRowInserted);
			graph.RowUpdated.AddHandler(BqlCommand.GetItemType(typeof(ClassID)), OnClassRowUpdated);
			graph.RowInserted.AddHandler<NotificationSource>(OnSourceRowInseted);
		}

		protected virtual void OnClassRowInserted(PXCache cache, PXRowInsertedEventArgs e)
		{
			if (e.Row == null || cache.GetValue(e.Row, typeof(ClassID).Name) == null) return;

			foreach (NotificationSetup modulePreferencesItem in GetModulePreferencesItems())
			{
				NotificationSource source = new NotificationSource();
				source.SetupID = modulePreferencesItem.SetupID;
				this.Cache.Insert(source);
			}
		}

		// should not be executed in a real life, since the ClassID is a key field
		public virtual void OnClassRowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
		{
			if (cache.Graph.IsCopyPasteContext)
			{
				foreach (var source in this.Select())
				{
					this.Cache.Delete(source);
				}
			}
		}

		protected virtual void OnSourceRowInseted(PXCache cache, PXRowInsertedEventArgs e)
		{
			if (cache.Graph.IsCopyPasteContext)
				return;

			NotificationSource source = (NotificationSource)e.Row;

			PXCache rCache = cache.Graph.Caches[typeof(NotificationRecipient)];

			foreach (NotificationSetupRecipient setupRecipient in SelectFrom<NotificationSetupRecipient>.Where<NotificationSetupRecipient.setupID.IsEqual<@P.AsGuid>>.View.Select(cache.Graph, source.SetupID))
			{
				try
				{
					NotificationRecipient rec = (NotificationRecipient)rCache.CreateInstance();

					rec.SetupID = source.SetupID;
					rec.ContactType = setupRecipient.ContactType;
					rec.ContactID = setupRecipient.ContactID;
					rec.Active = setupRecipient.Active;
					rec.AddTo = setupRecipient.AddTo;

					rCache.Insert(rec);
				}
				catch (Exception ex)
				{
					PXTrace.WriteError(ex);
				}
			}
		}

		private IEnumerable<NotificationSetup> GetModulePreferencesItems()
		{
			foreach (object rec in setupNotifications.SelectMulti())
			{
				NotificationSetup modulePreferencesItem = PXResult.Unwrap<NotificationSetup>(rec);
				if (modulePreferencesItem == null) continue;
				yield return modulePreferencesItem;
			}
		}
	}

	#endregion

	#region CRNotificationSourceList

	// used for entity-level mailings
	public class CRNotificationSourceList<Source, SourceClass, NotificationType> : EPDependNoteList<NotificationSource, NotificationSource.refNoteID, Source>
		where Source : class, IBqlTable
		where SourceClass : class, IBqlField
		where NotificationType : class, IBqlOperand
	{
		protected readonly PXView _SourceView;
		protected readonly PXView _ClassView;

		public CRNotificationSourceList(PXGraph graph)
			: base(graph)
		{
			this.View = new PXView(graph, false, SelectFrom<NotificationSource>.OrderBy<NotificationSource.setupID_description.Asc, NotificationSource.nBranchID_description.Asc>.View.GetCommand(), new PXSelectDelegate(NotificationSources));

			_SourceView = new PXView(graph, false,
				BqlCommand.CreateInstance(
				BqlCommand.Compose(typeof(Select<,>), typeof(NotificationSource), ComposeWhere)));

			_ClassView = new PXView(graph, true, BqlTemplate.OfCommand<
					SelectFrom<
						NotificationSource>
					.InnerJoin<NotificationSetup>
						.On<NotificationSetup.setupID.IsEqual<NotificationSource.setupID>>
					.Where<
						NotificationSetup.sourceCD.IsEqual<BqlPlaceholder.T.AsField>
						.And<NotificationSource.classID.IsEqual<BqlPlaceholder.C.AsField.AsOptional>>>>
				.Replace<BqlPlaceholder.T>(typeof(NotificationType))
				.Replace<BqlPlaceholder.C>(typeof(SourceClass))
				.ToCommand());

			PXUIFieldAttribute.SetVisible<NotificationSource.overrideSource>(this.Cache, null, true);
			PXUIFieldAttribute.SetVisibility<NotificationSource.overrideSource>(this.Cache, null, PXUIVisibility.Visible);

			graph.RowPersisting.AddHandler<NotificationSource>(OnRowPersisting);
			graph.RowDeleting.AddHandler<NotificationSource>(OnRowDeleting);
			graph.RowSelected.AddHandler<NotificationSource>(OnRowSelected);
			graph.FieldUpdated.AddHandler<NotificationSource.overrideSource>(OnFieldUpdated_OverrideSource);
		}

		protected virtual IEnumerable NotificationSources()
		{
			List<NotificationSource> result = new List<NotificationSource>();
			foreach (NotificationSource item in _SourceView.SelectMulti())
			{
				result.Add(item);
			}

			if (this._Graph.IsCopyPasteContext)
				return result;

			foreach (NotificationSource classItem in GetClassItems())
			{
				if (result.Find(i => i.SetupID == classItem.SetupID && i.NBranchID == classItem.NBranchID) == null)
					result.Add(classItem);
			}
			return result;
		}

		protected virtual void OnRowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			NotificationSource row = (NotificationSource)e.Row;

			foreach (NotificationSource classItem in GetClassItems().Where(classItem => classItem.SetupID == row.SetupID && classItem.NBranchID == row.NBranchID))
			{
				if (e.ExternalCall || row.OverrideSource == false)
				{
					e.Cancel = true;
					throw new PXRowPersistingException(typeof(NotificationSource).Name, null, MessagesNoPrefix.DeleteClassNotification);
				}
			}

			if (!e.Cancel)
				this.View.RequestRefresh();
		}

		protected virtual void OnRowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			NotificationSource row = (NotificationSource)e.Row;
			if (row?.ClassID != null)
			{
				if (e.Operation == PXDBOperation.Delete)
					e.Cancel = true;

				if (e.Operation == PXDBOperation.Update)
				{
					sender.SetStatus(row, PXEntryStatus.Deleted);
					NotificationSource predefaultedRecord = (NotificationSource)sender.CreateInstance();
					predefaultedRecord.SetupID = row.SetupID;
					predefaultedRecord.NBranchID = row.NBranchID;
					predefaultedRecord = sender.InitNewRow(predefaultedRecord);

					NotificationSource overriddenSource = PXCache<NotificationSource>.CreateCopy(row);
					overriddenSource.NBranchID = predefaultedRecord.NBranchID;
					overriddenSource.SourceID = predefaultedRecord.SourceID;
					overriddenSource.RefNoteID = predefaultedRecord.RefNoteID;
					overriddenSource.ClassID = null;
					overriddenSource = (NotificationSource)sender.Update(overriddenSource);
					if (overriddenSource != null)
					{
						sender.PersistInserted(overriddenSource);
						sender.Normalize();
						sender.SetStatus(overriddenSource, PXEntryStatus.Notchanged);
						PXCache source = sender.Graph.Caches[BqlCommand.GetItemType(SourceNoteID)];
						Guid? refNoteID = (Guid?)source.GetValue(source.Current, SourceNoteID.Name);
						if (refNoteID != null)
						{
							PXCache cache = sender.Graph.Caches[typeof(NotificationRecipient)];

							foreach (NotificationRecipient r in PXSelect<NotificationRecipient,
							Where<NotificationRecipient.sourceID, Equal<Required<NotificationRecipient.sourceID>>,
							  And<NotificationRecipient.refNoteID, Equal<Required<NotificationRecipient.refNoteID>>,
								And<NotificationRecipient.classID, IsNotNull>>>>
							.Select(sender.Graph, row.SourceID, refNoteID))
							{
								if (cache.GetStatus(r) == PXEntryStatus.Inserted)
								{
									NotificationRecipient u1 = (NotificationRecipient)cache.CreateCopy(r);
									u1.SourceID = overriddenSource.SourceID;
									cache.Update(u1);
									cache.PersistInserted(u1);
								}

								if (cache.GetStatus(r) == PXEntryStatus.Updated ||
									cache.GetStatus(r) == PXEntryStatus.Inserted) continue;
								NotificationRecipient u = (NotificationRecipient)cache.CreateCopy(r);
								u.SourceID = overriddenSource.SourceID;
								u.ClassID = null;
								cache.Update(u);
							}

							cache.Clear();
						}
					}
					e.Cancel = true;
				}
			}
		}

		public virtual void OnRowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (e.Row == null) return;
			NotificationSource row = (NotificationSource)e.Row;
			bool existsInClass = GetClassItems().Any(cs => cs.SetupID == row.SetupID);

			// Acuminator disable once PX1047 RowChangesInEventHandlersForbiddenForArgs [Unbound field, the most suitable place unfortunately...]
			row.OverrideSource = existsInClass && row.RefNoteID != null;
		}

		public virtual void OnFieldUpdated_OverrideSource(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			NotificationSource row = (NotificationSource)e.Row;
			if (row == null || row.OverrideSource == true) return;

			// rollback the change because otherwise this will raise an exception in OnRowDeleting
			row.OverrideSource = true;

			cache.Delete(row);
		}

		private IEnumerable<NotificationSource> GetClassItems()
		{
			foreach (object rec in _ClassView.SelectMulti())
			{
				NotificationSource classItem = PXResult.Unwrap<NotificationSource>(rec);
				if (classItem == null) continue;
				yield return classItem;
			}
		}
	}

	#endregion

	#region CRNotificationRecipientList

	// used for entity-level mailings
	public class CRNotificationRecipientList<Source, SourceClassID> : EPDependNoteList<NotificationRecipient, NotificationRecipient.refNoteID, Source>
		where Source : class, IBqlTable
		where SourceClassID : class, IBqlField
	{
		protected readonly PXView _SourceView;
		protected readonly PXView _ClassView;

		public CRNotificationRecipientList(PXGraph graph)
			: base(graph)
		{
			this.View = new PXView(graph, false, SelectFrom<NotificationRecipient>.OrderBy<NotificationRecipient.orderID.Asc>.View.GetCommand(), new PXSelectDelegate(NotificationRecipients));

			_SourceView = new PXView(graph, false, BqlTemplate.OfCommand<
					SelectFrom<
						NotificationRecipient>
					.Where<
						NotificationRecipient.sourceID.IsEqual<NotificationSource.sourceID.AsOptional>
						.And<NotificationRecipient.refNoteID.IsEqual<BqlPlaceholder.N.AsField.FromCurrent>>>>
				.Replace<BqlPlaceholder.N>(this.SourceNoteID)
				.ToCommand());


			_ClassView = new PXView(graph, true, BqlTemplate.OfCommand<
					SelectFrom<NotificationRecipient>
					.Where<
						NotificationRecipient.classID.IsEqual<BqlPlaceholder.A.AsField.FromCurrent>
						.And<NotificationRecipient.setupID.IsEqual<NotificationSource.setupID.FromCurrent>>
						.And<NotificationRecipient.refNoteID.IsNull>>>
				.Replace<BqlPlaceholder.A>(typeof(SourceClassID))
				.ToCommand());

			graph.RowPersisting.AddHandler<NotificationRecipient>(OnRowPersisting);
			graph.RowSelected.AddHandler<NotificationRecipient>(OnRowSeleted);
			graph.RowDeleting.AddHandler<NotificationRecipient>(OnRowDeleting);
			graph.RowInserting.AddHandler<NotificationRecipient>(OnRowInserting);

			graph.FieldUpdated.AddHandler<NotificationSource.overrideSource>(Source_OnFieldUpdated_OverrideSource);
		}


		protected virtual IEnumerable NotificationRecipients()
		{
			var result = new List<NotificationRecipient>();
			foreach (NotificationRecipient item in _SourceView.SelectMulti())
			{
				item.OrderID = item.NotificationID;
				result.Add(item);
			}

			foreach (NotificationRecipient classItem in GetClassItems())
			{
				NotificationRecipient item = result.Find(i =>
					i.ContactType == classItem.ContactType &&
					i.ContactID == classItem.ContactID);
				if (item == null)
				{
					item = classItem;
					result.Add(item);
				}
				item.OrderID = int.MinValue + classItem.NotificationID;
			}
			return result;
		}

		protected override void Source_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			sender.Current = e.Row;
			internalDelete = true;
			try
			{
				foreach (NotificationRecipient item in _SourceView.SelectMulti())
				{
					this._SourceView.Cache.Delete(item);
				}
			}
			finally
			{
				internalDelete = false;
			}
		}
		private bool internalDelete;

		protected virtual void OnRowSeleted(PXCache sender, PXRowSelectedEventArgs e)
		{
			NotificationRecipient row = (NotificationRecipient)e.Row;
			if (row == null) return;
			bool updatableContractID =
				(row.ContactType == NotificationContactType.Contact ||
			   row.ContactType == NotificationContactType.Employee);
			bool updatableContactType = !GetClassItems().Any(classItem => row.ContactType == classItem.ContactType &&
																		  row.ContactID == classItem.ContactID);

			PXUIFieldAttribute.SetEnabled(sender, row, typeof(NotificationRecipient.contactID).Name, updatableContactType && updatableContractID);
			PXUIFieldAttribute.SetEnabled(sender, row, typeof(NotificationRecipient.contactType).Name, updatableContactType);
		}
		protected virtual void OnRowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			NotificationRecipient row = (NotificationRecipient)e.Row;

			if (e.Operation == PXDBOperation.Insert)
			{
				NotificationSource source =
						PXSelectReadonly<NotificationSource,
						Where<NotificationSource.setupID, Equal<Required<NotificationSource.setupID>>,
							And<NotificationSource.refNoteID, Equal<Required<NotificationSource.refNoteID>>>>>.
							Select(sender.Graph, row.SetupID, row.RefNoteID);
				if (source != null)
				{
					if (_Graph.IsImport is false
						&& sender.Graph.Caches[typeof(NotificationSource)].GetStatus(source) == PXEntryStatus.Updated)
					{
						e.Cancel = true;
					}
				}
				else
				{
					// There's no NotificationSource with Override = true.
					// Such NotificationSource will be created later in CRNotificationSourceList.OnRowPersisting.
					// This will relink new NotificationRecipient to the newly created NotificationSource, so right now - just skip
					e.Cancel = true;
				}
			}


			if (row.RefNoteID == null)
			{
				if (e.Operation == PXDBOperation.Update)
				{
					sender.Remove(row);
					NotificationRecipient ins = (NotificationRecipient)sender.Insert();
					NotificationRecipient clone = PXCache<NotificationRecipient>.CreateCopy(row);
					clone.NotificationID = ins.NotificationID;
					clone.RefNoteID = ins.RefNoteID;
					clone.ClassID = null;
					NotificationSource source =
						PXSelectReadonly<NotificationSource,
						Where<NotificationSource.setupID, Equal<Required<NotificationSource.setupID>>,
							And<NotificationSource.refNoteID, Equal<Required<NotificationSource.refNoteID>>>>>.
							Select(sender.Graph, row.SetupID, row.RefNoteID);
					if (source != null)
						clone.SourceID = source.SourceID;

					clone = (NotificationRecipient)sender.Update(clone);
					if (clone != null)
					{
						sender.PersistInserted(clone);
						sender.Normalize();
						sender.SetStatus(clone, PXEntryStatus.Notchanged);
					}
					e.Cancel = true;
				}
			}
			else
			{
				var sourceCache = sender.Graph.Caches<NotificationSource>();
				NotificationSource source = SelectFrom<NotificationSource>
								.Where<NotificationSource.sourceID.IsEqual<@P.AsInt>
									.And<NotificationSource.refNoteID.IsNull>>
								.View
								.SelectSingleBound(sender.Graph, null, row.SourceID);
				// changed base cases marked as deleted (but prevented from deletion ?\(�_o)/? )
				// and new related to current document are created
				// if mark as updated - it will have override
				if (sourceCache.GetStatus(source).IsIn(PXEntryStatus.Notchanged, PXEntryStatus.Held))
				{
					sourceCache.SetStatus(source, PXEntryStatus.Updated);
				}
			}
		}
		protected virtual void OnRowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			if (internalDelete) return;
			NotificationRecipient row = (NotificationRecipient)e.Row;
			foreach (NotificationRecipient classItem in GetClassItems())
				if (classItem.SetupID == row.SetupID &&
					  classItem.ContactType == row.ContactType &&
						classItem.ContactID == row.ContactID)
				{
					if (row.RefNoteID == null)
					{
						e.Cancel = true;
						throw new PXRowPersistingException(typeof(NotificationRecipient).Name, null, MessagesNoPrefix.DeleteClassNotification);
					}
				}
			if (!e.Cancel)
				this.View.RequestRefresh();
		}

		protected virtual void OnRowInserting(PXCache sender, PXRowInsertingEventArgs e)
		{
			if (e.Row != null)
			{
				NotificationRecipient r = (NotificationRecipient)e.Row;
				NotificationSource source = (NotificationSource)sender.Graph.Caches[typeof(NotificationSource)].Current;
				r.ClassID = source != null ? source.ClassID : null;
			}
		}

		public virtual void Source_OnFieldUpdated_OverrideSource(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			NotificationSource row = (NotificationSource)e.Row;
			if (row == null || row.OverrideSource == true) return;

			foreach (var recipient in _SourceView.SelectMulti())
			{
				this.Cache.Delete(recipient);
			}
		}

		private IEnumerable<NotificationRecipient> GetClassItems()
		{
			foreach (object rec in _ClassView.SelectMulti())
			{
				NotificationRecipient classItem = PXResult.Unwrap<NotificationRecipient>(rec);
				if (classItem == null) continue;
				yield return classItem;
			}
		}
	}

	#endregion

	#region CRSubscriptionsSelect

	public sealed class CRSubscriptionsSelect
	{
		public static IEnumerable Select(PXGraph graph, int? mailListID)
		{
			var startRow = PXView.StartRow;
			int totalRows = 0;

			var list = Select(graph, mailListID, PXView.Searches, PXView.SortColumns, PXView.Descendings,
								   ref startRow, PXView.MaximumRows, ref totalRows);

			PXView.StartRow = 0;
			return list;
		}

		public static IEnumerable Select(PXGraph graph, int? mailListID, object[] searches, string[] sortColumns, bool[] descendings, ref int startRow, int maxRows, ref int totalRows)
		{
			CRMarketingList list;
			if (mailListID == null ||
				(list = (CRMarketingList)PXSelect<CRMarketingList>.Search<CRMarketingList.marketingListID>(graph, mailListID)) == null)
			{
				return new PXResultset<Contact, BAccount, BAccountParent, Address, State>();
			}

			BqlCommand command = new Select2<Contact,
				LeftJoin<CRMarketingListMember,
					On<CRMarketingListMember.contactID, Equal<Contact.contactID>,
					And<CRMarketingListMember.marketingListID, Equal<Current<CRMarketingList.marketingListID>>>>,
				LeftJoin<BAccount,
					On<BAccount.bAccountID, Equal<Contact.bAccountID>>,
				LeftJoin<BAccountParent,
					On<BAccountParent.bAccountID, Equal<Contact.parentBAccountID>>,
				LeftJoin<Address,
					On<Address.addressID, Equal<Contact.defAddressID>>,
				LeftJoin<State,
					On<State.countryID, Equal<Address.countryID>,
						And<State.stateID, Equal<Address.state>>>,
				LeftJoin<GL.Branch,
					On<GL.Branch.bAccountID, Equal<Contact.bAccountID>,
					And<Contact.contactType, Equal<ContactTypesAttribute.bAccountProperty>>>,
				LeftJoin<CRLead,
					On<CRLead.contactID.IsEqual<Contact.contactID>>>>>>>>>,
				Where<
					GL.Branch.branchID, IsNull>>();

			var view = new PXView(graph, true, command);

			var sorts = new List<string>()
			{
				nameof(CRMarketingListMember) + "__" + nameof(CRMarketingListMember.IsSubscribed),
				nameof(Contact.MemberName),
				nameof(Contact.ContactID)
			};

			var descs = new List<bool>()
			{
				false,
				false,
				false
			};

			var search = new List<object>()
			{
				null,
				null,
				null
			};
			search.AddRange(searches);

			return view.Select(null, null, search.ToArray(), sorts.ToArray(), descs.ToArray(), PXView.Filters, ref startRow, maxRows, ref totalRows);
		}

			}

	#endregion

	#region CRCaseActivityHelper<TableRefNoteID>

	public class CRCaseActivityHelper
	{
		#region Ctor

		public static CRCaseActivityHelper Attach(PXGraph graph)
		{
			var res = new CRCaseActivityHelper();

			graph.RowInserted.AddHandler<PMTimeActivity>(res.ActivityRowInserted);
			graph.RowSelected.AddHandler<PMTimeActivity>(res.ActivityRowSelected);
			graph.RowUpdated.AddHandler<PMTimeActivity>(res.ActivityRowUpdated);

			return res;
		}
		#endregion

		#region Event Handlers

		protected virtual void ActivityRowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			var item = e.Row as PMTimeActivity;
			if (item == null) return;

			var graph = sender.Graph;
			var @case = GetCase(graph, item.RefNoteID);
			if (@case != null && @case.Released == true) item.IsBillable = false;
		}

		protected virtual void ActivityRowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			var item = e.Row as PMTimeActivity;
			var oldItem = e.OldRow as PMTimeActivity;
			if (item == null || oldItem == null) return;

			var graph = sender.Graph;
			var @case = GetCase(graph, item.RefNoteID);
			if (@case != null && @case.Released == true) item.IsBillable = false;
		}

		protected virtual void ActivityRowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			var item = e.Row as PMTimeActivity;
			if (item == null || !string.IsNullOrEmpty(item.TimeCardCD)) return;

			var graph = sender.Graph;
			var @case = GetCase(graph, item.RefNoteID);
			if (@case != null && @case.Released == true)
				PXUIFieldAttribute.SetEnabled<PMTimeActivity.isBillable>(sender, item, false);
		}

		#endregion

		#region Private Methods

		private CRCase GetCase(PXGraph graph, object refNoteID)
		{
			if (refNoteID == null) return null;
			return (CRCase)PXSelectJoin<CRCase,
				InnerJoin<CRActivityLink,
					On<CRActivityLink.refNoteID, Equal<CRCase.noteID>>>,
				Where<CRActivityLink.noteID, Equal<Required<PMTimeActivity.refNoteID>>>>.
				SelectWindowed(graph, 0, 1, refNoteID);
		}

		#endregion
	}

	#endregion

	#region CRAttribute

	public class CRAttribute
	{
		public class Attribute
		{
			public readonly string ID;
			public readonly string Description;
			public readonly int? ControlType;
			public readonly string EntryMask;
			public readonly string RegExp;
			public readonly string List;
			public readonly bool IsInternal;
			public readonly int Precision;

			public Attribute(PXDataRecord record)
			{
				ID = record.GetString(0);
				Description = record.GetString(1);
				ControlType = record.GetInt32(2);
				EntryMask = record.GetString(3);
				RegExp = record.GetString(4);
				List = record.GetString(5);
				IsInternal = record.GetBoolean(6) == true;
				Precision = record.GetInt32(7) ?? 0;
				Values = new List<AttributeValue>();
			}

			protected Attribute(Attribute clone)
			{
				this.ID = clone.ID;
				this.Description = clone.Description;
				this.ControlType = clone.ControlType;
				this.EntryMask = clone.EntryMask;
				this.RegExp = clone.RegExp;
				this.List = clone.List;
				this.IsInternal = clone.IsInternal;
				this.Precision = clone.Precision;
				this.Values = clone.Values;
			}

			public void AddValue(AttributeValue value)
			{
				Values.Add(value);
			}

			public readonly List<AttributeValue> Values;

			public PX.CS.KeyValueHelper.Attribute ToPlatformAttribute()
			{
				return new PX.CS.KeyValueHelper.Attribute(Description, ControlType ?? 1, EntryMask, RegExp, IsInternal, null, null, Precision, Values?.Select(v => v.ToPlatformAttributeValue()));
			}
		}

		public class AttributeValue
		{
			public readonly string ValueID;
			public readonly string Description;
			public readonly bool Disabled;

			public AttributeValue(PXDataRecord record)
			{
				ValueID = record.GetString(1);
				Description = record.GetString(2);
				Disabled = record.GetBoolean(3) == true;
			}

			public PX.CS.KeyValueHelper.AttributeValue ToPlatformAttributeValue()
			{
				return new PX.CS.KeyValueHelper.AttributeValue(ValueID, Description, Disabled, false);
			}
		}

		[DebuggerDisplay("ID={ID} Description={Description} Required={Required} IsActive={IsActive}")]
		public class AttributeExt : Attribute
		{
			public readonly string DefaultValue;
			public readonly bool Required;
			public readonly bool IsActive;
			public readonly string AttributeCategory;
			public bool NotInClass;

			public AttributeExt(Attribute attr, string defaultValue, bool required, bool isActive)
				: this(attr, defaultValue, required, isActive, null)
			{
			}

			public AttributeExt(Attribute attr, string defaultValue, bool required, bool isActive, string attributeCategory)
				: base(attr)
			{
				DefaultValue = defaultValue;
				Required = required;
				IsActive = isActive;
				AttributeCategory = attributeCategory;
			}
		}

		public class AttributeList : DList<string, Attribute>
		{
			private readonly bool useDescriptionAsKey;
			public AttributeList(bool useDescriptionAsKey = false)
				: base(StringComparer.InvariantCultureIgnoreCase, DefaultCapacity, DefaultDictionaryCreationThreshold, true)
			{
				this.useDescriptionAsKey = useDescriptionAsKey;
			}
			protected override string GetKeyForItem(Attribute item)
			{
				return useDescriptionAsKey && !item.Description.IsNullOrEmpty() ? item.Description : item.ID;
			}

			public override Attribute this[string key]
			{
				get
				{
					Attribute e;
					return TryGetValue(key, out e) ? e : null;

				}
			}
		}

		public class ClassAttributeList : DList<string, AttributeExt>
		{
			public ClassAttributeList()
				: base(StringComparer.InvariantCultureIgnoreCase, DefaultCapacity, DefaultDictionaryCreationThreshold, true)
			{

			}
			protected override string GetKeyForItem(AttributeExt item)
			{
				return item.ID;
			}
			public override AttributeExt this[string key]
			{
				get
				{
					AttributeExt e;
					return TryGetValue(key, out e) ? e : null;
				}
			}
		}

		private class Definition : IPrefetchable
		{
			public readonly AttributeList Attributes;
			public readonly AttributeList AttributesByDescr;
			public readonly Dictionary<string, AttributeList> EntityAttributes;
			public readonly Dictionary<string, Dictionary<string, ClassAttributeList>> ClassAttributes;

			public Definition()
			{
				Attributes = new AttributeList();
				AttributesByDescr = new AttributeList(true);
				ClassAttributes = new Dictionary<string, Dictionary<string, ClassAttributeList>>(StringComparer.InvariantCultureIgnoreCase);
				EntityAttributes = new Dictionary<string, AttributeList>(StringComparer.InvariantCultureIgnoreCase);
			}
			public void Prefetch()
			{
				using (new PXConnectionScope())
				{
					Attributes.Clear();
					AttributesByDescr.Clear();
					foreach (PXDataRecord record in PXDatabase.SelectMulti<CSAttribute>(
						new PXDataField(typeof(CSAttribute.attributeID).Name),
						PXDBLocalizableStringAttribute.GetValueSelect(typeof(CSAttribute).Name, typeof(CSAttribute.description).Name, false),
						new PXDataField(typeof(CSAttribute.controlType).Name),
						new PXDataField(typeof(CSAttribute.entryMask).Name),
						new PXDataField(typeof(CSAttribute.regExp).Name),
						PXDBLocalizableStringAttribute.GetValueSelect(typeof(CSAttribute).Name, typeof(CSAttribute.list).Name, true),
						new PXDataField(typeof(CSAttribute.isInternal).Name),
						new PXDataField(typeof(CSAttribute.precision).Name)
						))
					{
						Attribute attr = new Attribute(record);
						Attributes.Add(attr);
						AttributesByDescr.Add(attr);
					}

					foreach (PXDataRecord record in PXDatabase.SelectMulti<CSAttributeDetail>(
						new PXDataField(typeof(CSAttributeDetail.attributeID).Name),
						new PXDataField(typeof(CSAttributeDetail.valueID).Name),
						PXDBLocalizableStringAttribute.GetValueSelect(typeof(CSAttributeDetail).Name, typeof(CSAttributeDetail.description).Name, false),
						new PXDataField(typeof(CSAttributeDetail.disabled).Name),
						new PXDataFieldOrder(typeof(CSAttributeDetail.attributeID).Name),
						new PXDataFieldOrder(typeof(CSAttributeDetail.sortOrder).Name)
						))
					{
						string id = record.GetString(0);
						Attribute attr;
						if (Attributes.TryGetValue(id, out attr))
						{
							attr.AddValue(new AttributeValue(record));
						}
					}

					foreach (PXDataRecord record in PXDatabase.SelectMulti<CSAttributeGroup>(
					   new PXDataField(typeof(CSAttributeGroup.entityType).Name),
					   new PXDataField(typeof(CSAttributeGroup.entityClassID).Name),
					   new PXDataField(typeof(CSAttributeGroup.attributeID).Name),
					   new PXDataField(typeof(CSAttributeGroup.defaultValue).Name),
					   new PXDataField(typeof(CSAttributeGroup.required).Name),
					   new PXDataField(typeof(CSAttributeGroup.isActive).Name),
					   new PXDataField(typeof(CSAttributeGroup.attributeCategory).Name),
					   new PXDataFieldOrder(typeof(CSAttributeGroup.entityType).Name),
					   new PXDataFieldOrder(typeof(CSAttributeGroup.entityClassID).Name),
					   new PXDataFieldOrder(typeof(CSAttributeGroup.sortOrder).Name),
					   new PXDataFieldOrder(typeof(CSAttributeGroup.attributeID).Name)))
					{
						string type = record.GetString(0);
						string classID = record.GetString(1);
						string id = record.GetString(2);

						Dictionary<string, ClassAttributeList> dict;
						AttributeList list;

						if (!EntityAttributes.TryGetValue(type, out list))
							EntityAttributes[type] = list = new AttributeList();

						if (!ClassAttributes.TryGetValue(type, out dict))
							ClassAttributes[type] = dict = new Dictionary<string, ClassAttributeList>(StringComparer.InvariantCultureIgnoreCase);

						ClassAttributeList group;
						if (!dict.TryGetValue(classID, out group))
							dict[classID] = group = new ClassAttributeList();

						Attribute attr;
						if (Attributes.TryGetValue(id, out attr))
						{
							list.Add(attr);
							group.Add(new AttributeExt(attr, record.GetString(3), record.GetBoolean(4) ?? false, record.GetBoolean(5) ?? true, record.GetString(6)));
						}
					}
				}
			}
		}

		private static Definition Definitions
		{
			get
			{
				var currentLanguage = PXDBLocalizableStringAttribute.IsEnabled
					? System.Threading.Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName
					: string.Empty;
				var slotKey = "CSAttributes" + currentLanguage;
				Definition defs = PX.Common.PXContext.GetSlot<Definition>(slotKey);
				if (defs == null)
				{
					defs = PX.Common.PXContext.SetSlot<Definition>(PXDatabase.GetSlot<Definition>(slotKey, typeof(CSAttribute), typeof(CSAttributeDetail), typeof(CSAttributeGroup)));
				}
				return defs;
			}
		}

		public static AttributeList Attributes
		{
			get
			{
				return Definitions.Attributes;
			}
		}
		public static AttributeList AttributesByDescr
		{
			get
			{
				return Definitions.AttributesByDescr;
			}
		}

		public static AttributeList EntityAttributes(string type)
		{
			AttributeList list;
			return Definitions.EntityAttributes.TryGetValue(type, out list) ? list : new AttributeList();
		}

		private static ClassAttributeList EntityAttributes(string type, string classID)
		{
			Dictionary<string, ClassAttributeList> typeList;
			ClassAttributeList list;
			if (type != null && classID != null &&
				Definitions.ClassAttributes.TryGetValue(type, out typeList) &&
				typeList.TryGetValue(classID, out list))
				return list;

			return new ClassAttributeList();
		}

		public static ClassAttributeList EntityAttributes(Type entityType, string classID)
		{
			return EntityAttributes(entityType.FullName, classID);
		}
	}

	#endregion

	#region CSAttributeGroupList

	public class CSAttributeGroupList<TClass, TEntity> : PXSelectBase<CSAttributeGroup>
		where TClass : class
	{
		private readonly string _classIdFieldName;
		private readonly Type _class;

		[InjectDependency]
		protected IScreenInfoCacheControl ScreenInfoCacheControl { get; set; }

		public CSAttributeGroupList(PXGraph graph)
		{
			_Graph = graph;

			var command = new Select3<CSAttributeGroup,
				InnerJoin<CSAttribute, On<CSAttributeGroup.attributeID, Equal<CSAttribute.attributeID>>>,
				OrderBy<Asc<CSAttributeGroup.entityClassID,
					Asc<CSAttributeGroup.entityType, Asc<CSAttributeGroup.sortOrder>>>>>();

			View = new PXView(graph, false, command, new PXSelectDelegate(SelectDelegate));

			if (typeof(IBqlTable).IsAssignableFrom(typeof(TClass)))
			{
				_class = typeof(TClass);
				_classIdFieldName = _Graph.Caches[_class].BqlKeys.Single().Name;
			}
			else if (typeof(IBqlField).IsAssignableFrom(typeof(TClass)))
			{
				_classIdFieldName = typeof(TClass).Name;
				_class = typeof(TClass).DeclaringType;
			}
			else
			{
				throw new PXArgumentException(typeof(TClass).Name);
			}

			_Graph.FieldDefaulting.AddHandler<CSAttributeGroup.entityType>((sender, e) =>
			{
				if (e.Row == null)
					return;
				e.NewValue = typeof(TEntity).FullName;
			});
			_Graph.FieldDefaulting.AddHandler<CSAttributeGroup.entityClassID>((sender, e) =>
			{
				if (e.Row == null)
					return;
				var entityClassCache = _Graph.Caches[_class];
				e.NewValue = entityClassCache.GetValue(entityClassCache.Current, _classIdFieldName)?.ToString();
			});
			_Graph.RowDeleted.AddHandler(_class, (sender, e) =>
			{
				foreach (PXResult<CSAttributeGroup> rec in SelectDelegate())
					this.Cache.Delete((CSAttributeGroup)rec);
			});
			_Graph.RowPersisted.AddHandler<CSAttributeGroup>((sender, e) =>
			{
				if (e.TranStatus == PXTranStatus.Completed
					&& PXPrimaryGraphAttribute.FindPrimaryGraph(sender.Graph.Caches[typeof(TEntity)], out Type graphType) != null)
				{
					foreach (string screenId in PXSiteMap.Provider.GetScreenIdsByGraphType(graphType))
					{
						ScreenInfoCacheControl.InvalidateCache(screenId);
					}
				}
			});


			_Graph.FieldSelecting.AddHandler<CSAttributeGroup.defaultValue>(CSAttributeGroup_DefaultValue_FieldSelecting);
			_Graph.RowDeleting.AddHandler<CSAttributeGroup>(OnRowDeleting);


			if (!graph.Views.Caches.Contains(typeof(CSAnswers)))
				graph.Views.Caches.Add(typeof(CSAnswers));
		}

		private void OnRowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			var attributeGroup = (CSAttributeGroup)e.Row;
			if (attributeGroup == null
				|| sender.GetStatus(e.Row) == PXEntryStatus.Inserted
				|| sender.GetStatus(e.Row) == PXEntryStatus.InsertedDeleted
				|| (_Graph.Caches[_class].Current != null && _Graph.Caches[_class].GetStatus(_Graph.Caches[_class].Current) == PXEntryStatus.Deleted))
				return;

			if (attributeGroup.IsActive == true)
				throw new PXSetPropertyException(Messages.AttributeCannotDeleteActive);

			if (!_Graph.IsContractBasedAPI && Ask("Warning", Messages.AttributeDeleteWarning, MessageButtons.OKCancel) != WebDialogResult.OK)
			{
				e.Cancel = true;
				return;
			}
			DeleteAttributesForGroup(_Graph, attributeGroup);
		}

		public static void DeleteAttributesForGroup(PXGraph graph, CSAttributeGroup attributeGroup)
		{
			Type entityType = PXBuildManager.GetType(attributeGroup.EntityType, false);
			if (entityType == null)
				throw new ArgumentNullException(nameof(entityType), $"Could not locate entity type {attributeGroup.EntityType}");
			var noteIdField = EntityHelper.GetNoteType(entityType);
			if (noteIdField == null)
				throw new ArgumentNullException(nameof(noteIdField), $"Could not locate NoteId field for {attributeGroup.EntityType}");
			var classIdField =
				graph.Caches[entityType].GetAttributes(null).OfType<CRAttributesFieldAttribute>().FirstOrDefault()?.ClassIdField;
			if (classIdField == null)
				throw new ArgumentNullException(nameof(classIdField), $"Could not locate ClassId field for {attributeGroup.EntityType}");

			var queryParameterValues = new List<object>
			{
				attributeGroup.EntityClassID,
				attributeGroup.EntityClassID,
				attributeGroup.AttributeID,
				attributeGroup.EntityType,
			};
			if (classIdField != null)
			{
				queryParameterValues[0] = graph.Caches[entityType].ValueFromString(classIdField.Name, attributeGroup.EntityClassID);
			}

			var classIdIsDbField =
				graph.Caches[entityType].GetAttributes(classIdField.Name)
					.Any(x =>
					{
						var type = x.GetType();
						return type.IsSubclassOf(typeof(PXDBFieldAttribute)) ||
							type == typeof(PXDBCalcedAttribute) ||
							type.IsSubclassOf(typeof(PXDBCalcedAttribute));
					});

			//ClassId can be constant
			if (!classIdIsDbField)
				classIdField = typeof(CSAttributeGroup.entityClassID);

			var graph2 = new PXGraph();

			Type requiredClassIdField = BqlCommand.Compose(typeof(Equal<>), typeof(Required<>), classIdField);

			var view = new PXView(graph2, false, BqlCommand.CreateInstance(
				BqlCommand.Compose(
					typeof(Select2<,,>), typeof(CSAttributeGroup),
					typeof(InnerJoin<,,>), typeof(CSAnswers), typeof(On<CSAnswers.attributeID, Equal<CSAttributeGroup.attributeID>>),
					typeof(InnerJoin<,>), entityType, typeof(On<,,>), noteIdField, typeof(Equal<CSAnswers.refNoteID>), typeof(And<,>),
						classIdField, requiredClassIdField,
					typeof(Where<CSAttributeGroup.entityClassID, Equal<Required<CSAttributeGroup.entityClassID>>,
							And<CSAttributeGroup.attributeID, Equal<Required<CSAttributeGroup.attributeID>>,
							And<CSAttributeGroup.entityType, Equal<Required<CSAttributeGroup.entityType>>>>>)
					)));

			var answers = view.SelectMultiBound(null, queryParameterValues.ToArray());

			if (answers.Count == 0)
				return;

			foreach (var resultSet in answers)
			{
				var answer = PXResult.Unwrap<CSAnswers>(resultSet);
				graph.Caches<CSAnswers>().Delete(answer);
			}
		}

		private void CSAttributeGroup_DefaultValue_FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			CSAttributeGroup row = (CSAttributeGroup)e.Row;
			if (row == null)
				return;

			CSAttribute attribute = new PXSelect<CSAttribute>(_Graph).Search<CSAttribute.attributeID>(row.AttributeID);
			var attributeDetails =
				PXSelect<CSAttributeDetail,
				Where<CSAttributeDetail.attributeID, Equal<Required<CSAttributeGroup.attributeID>>>,
				OrderBy<Asc<CSAttributeDetail.sortOrder>>>
				.Select(_Graph, row.AttributeID).FirstTableItems;

			var question = attribute == null
				? null
				: new PX.CS.KeyValueHelper.Attribute(
					new PX.CS.CSAttribute().PopulateFrom(attribute),
					attributeDetails.Select(o => new PX.CS.CSAttributeDetail().PopulateFrom(o)));

			e.ReturnState = PX.CS.KeyValueHelper.MakeFieldState(question, "DefaultValue", e.ReturnState, row.Required == true ? 1 : -1);
		}

		protected virtual IEnumerable SelectDelegate()
		{
			var entityClassCache = _Graph.Caches[_class];
			var row = entityClassCache.Current;

			if (row == null)
				yield break;

			var classIdValue = entityClassCache.GetValue(row, _classIdFieldName);

			if (classIdValue == null)
				yield break;

			var resultSet =
				new PXSelectJoin
					<CSAttributeGroup,
						InnerJoin<CSAttribute, On<CSAttributeGroup.attributeID, Equal<CSAttribute.attributeID>>>,
						Where<CSAttributeGroup.entityClassID, Equal<Required<CSAttributeGroup.entityClassID>>,
							 And<CSAttributeGroup.entityType, Equal<Required<CSAttributeGroup.entityType>>>>>(_Graph)
					.Select(classIdValue.ToString(), typeof(TEntity).FullName);

			foreach (var record in resultSet)
			{
				var attributeGroup = PXResult.Unwrap<CSAttributeGroup>(record);

				if (attributeGroup != null)
					yield return record;
			}
		}
	}

	#endregion

	#region CRAttributeList

	public class CRAttributeList<TEntity> : PXSelectBase<CSAnswers>
	{
		#region TypeNameConst
		public class TypeNameConst : PX.Data.BQL.BqlString.Constant<TypeNameConst>
		{
			public TypeNameConst() : base(typeof(TEntity).FullName) { }
		}
		#endregion

		private readonly EntityHelper _helper;
		private const string CbApiValueFieldName = "Value$value";
		private const string CbApiAttributeIDFieldName = "AttributeID$value";

		public virtual bool ForceValidationInUnattendedMode { get; set; }

		public CRAttributeList(PXGraph graph)
		{
			_Graph = graph;
			_helper = new EntityHelper(graph);

			View = graph.IsExport
				? GetExportOptimizedView()
				: new PXView(graph, false,
				new Select3<CSAnswers, OrderBy<Asc<CSAnswers.order>>>(),
				new PXSelectDelegate(SelectDelegate));

			PXDependToCacheAttribute.AddDependencies(View, new[] { typeof(TEntity) });

			_Graph.EnsureCachePersistence(typeof(CSAnswers));
			PXDBAttributeAttribute.Activate(_Graph.Caches[typeof(TEntity)]);
			_Graph.FieldUpdating.AddHandler<CSAnswers.value>(FieldUpdatingHandler);
			_Graph.FieldSelecting.AddHandler<CSAnswers.value>(FieldSelectingHandler);
			_Graph.FieldSelecting.AddHandler<CSAnswers.isRequired>(IsRequiredSelectingHandler);
			_Graph.FieldSelecting.AddHandler<CSAnswers.attributeCategory>(AttributeCategorySelectingHandler);
			_Graph.FieldSelecting.AddHandler<CSAnswers.attributeID>(AttrFieldSelectingHandler);
			_Graph.RowPersisting.AddHandler<CSAnswers>(RowPersistingHandler);
			_Graph.RowPersisting.AddHandler<TEntity>(ReferenceRowPersistingHandler);
			_Graph.RowUpdating.AddHandler<TEntity>(ReferenceRowUpdatingHandler);
			_Graph.RowDeleted.AddHandler<TEntity>(ReferenceRowDeletedHandler);
			_Graph.RowInserted.AddHandler<TEntity>(RowInsertedHandler);

			_Graph.Caches<CSAnswers>().Fields.Add(CbApiValueFieldName);
			_Graph.Caches<CSAnswers>().Fields.Add(CbApiAttributeIDFieldName);
			_Graph.FieldSelecting.AddHandler(typeof(CSAnswers), CbApiValueFieldName, CbApiValueFieldSelectingHandler);
			_Graph.FieldSelecting.AddHandler(typeof(CSAnswers), CbApiAttributeIDFieldName, CbApiAttributeIdFieldSelectingHandler);
		}

		private PXView GetExportOptimizedView()
		{
			var instance = _Graph.Caches[typeof(TEntity)].CreateInstance();
			var classIdField = GetClassIdField(instance);
			var noteIdField = typeof(TEntity).GetNestedType(nameof(CSAttribute.noteID));

			var command = BqlTemplate.OfCommand<
					Select2<CSAnswers,
						InnerJoin<CSAttribute,
							On<CSAnswers.attributeID, Equal<CSAttribute.attributeID>>,
						InnerJoin<CSAttributeGroup,
							On<CSAnswers.attributeID, Equal<CSAttributeGroup.attributeID>>>>,
						Where<CSAttributeGroup.isActive, Equal<True>,
							And<CSAttributeGroup.entityType, Equal<TypeNameConst>,
							And<CSAttributeGroup.entityClassID, Equal<Current<BqlPlaceholder.A>>,
							And<CSAnswers.refNoteID, Equal<Current<BqlPlaceholder.B>>>>>>>>
					.Replace<BqlPlaceholder.A>(classIdField)
					.Replace<BqlPlaceholder.B>(noteIdField)
					.ToCommand();

			return new PXView(_Graph, true, command);
		}

		protected virtual IEnumerable SelectDelegate()
		{
			var currentObject = _Graph.Caches[typeof(TEntity)].Current;
			return SelectInternal(currentObject);
		}

		protected Guid? GetNoteId(object row)
		{
			return _helper.GetEntityNoteID(row);
		}

		protected Type GetClassIdField(object row)
		{
			if (row == null)
				return null;


			var fieldAttribute =
				_Graph.Caches[row.GetType()].GetAttributes(row, null)
					.OfType<CRAttributesFieldAttribute>()
					.FirstOrDefault();

			if (fieldAttribute == null)
				return null;

			return fieldAttribute.ClassIdField;
		}

		protected Type GetEntityTypeFromAttribute(object row)
		{
			var classIdField = GetClassIdField(row);
			if (classIdField == null)
				return null;

			return classIdField.DeclaringType;
		}

		protected string GetClassId(object row)
		{
			var classIdField = GetClassIdField(row);
			if (classIdField == null)
				return null;

			var entityCache = _Graph.Caches[row.GetType()];

			var classIdValue = entityCache.GetValue(row, classIdField.Name);

			return classIdValue?.ToString();
		}

		protected virtual PXCache GetAnswers()
		{
			return _Graph.Caches[typeof(CSAnswers)];
		}

		private (string id, string description) GetClassIdAndDescription(object row)
		{
			var classIdField = GetClassIdField(row);
			if (classIdField == null)
				return default;

			var entityCache = _Graph.Caches[row.GetType()];

			var classIdValue = entityCache.GetValue(row, classIdField.Name)?.ToString();
			var descrValue = (entityCache.GetStateExt(row, classIdField.Name) as PXFieldState)?.Value?.ToString().Trim();

			return (classIdValue, descrValue ?? classIdValue);
		}

		[PXInternalUseOnly]
		public IEnumerable<CSAnswers> SelectInternal(object row)
		{
			return SelectInternal(_Graph, row);
		}

		[PXInternalUseOnly]
		public IEnumerable<CSAnswers> SelectInternal(PXGraph graph, object row)
		{
			if (row == null)
				yield break;

			var noteId = GetNoteId(row);

			if (!noteId.HasValue)
				yield break;

			var answerCache = graph.Caches[typeof(CSAnswers)];
			var entityCache = graph.Caches[row.GetType()];

			List<CSAnswers> answerList;

			var status = entityCache.GetStatus(row);

			if (status == PXEntryStatus.Inserted || status == PXEntryStatus.InsertedDeleted)
			{
				answerList = answerCache.Inserted.Cast<CSAnswers>().Where(x => x.RefNoteID == noteId &&
					 !MatrixAttributeSelectorAttribute.DummyAttributeName.Equals(x.AttributeID, StringComparison.OrdinalIgnoreCase)).ToList();
			}
			else
			{
				answerList = PXSelect<CSAnswers, Where<CSAnswers.refNoteID, Equal<Required<CSAnswers.refNoteID>>,
					And<CSAnswers.attributeID, NotEqual<MatrixAttributeSelectorAttribute.dummyAttributeName>>>>
					.Select(graph, noteId).FirstTableItems.ToList();
			}

			var classId = GetClassId(row);

			CRAttribute.ClassAttributeList classAttributeList = new CRAttribute.ClassAttributeList();

			if (classId != null)
			{
				classAttributeList = CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(row), classId);
				classAttributeList.Where(_ => _.NotInClass)
					.Select(_ => _.ID)
					.ToList()
					.ForEach(_ => classAttributeList.Remove(_));
			}
			//when coming from Import scenarios there might be attributes which don't belong to entity's current attribute class or the entity might not have any attribute class at all
			if (graph.IsImport && PXView.SortColumns.Any() && PXView.Searches.Any())
			{
				var columnIndex = Array.FindIndex(PXView.SortColumns,
					x => x.Equals(typeof(CSAnswers.attributeID).Name, StringComparison.OrdinalIgnoreCase));

				if (columnIndex >= 0 && columnIndex < PXView.Searches.Length)
				{
					var searchValue = PXView.Searches[columnIndex];

					if (searchValue != null)
					{
						//searchValue can be either AttributeId or Description
						var attributeDefinition = CRAttribute.Attributes[searchValue.ToString()] ??
											 CRAttribute.AttributesByDescr[searchValue.ToString()];

						if (attributeDefinition == null)
						{
							string message = GetSelectInternalExceptionMessage();
							throw new PXSetPropertyException(message, searchValue.ToString());
						}
						else if (classAttributeList[attributeDefinition.ID] == null)
							classAttributeList.Add(new CRAttribute.AttributeExt(attributeDefinition, null, false, true) { NotInClass = true });
					}
				}
			}

			if (answerList.Count == 0 && classAttributeList.Count == 0)
				yield break;

			//attribute identifiers that are contained in class attribute list but not in CSAnswers cache/table
			List<string> attributeIdListClass =
				classAttributeList.Select(x => x.ID)
					.Except(answerList.Select(x => x.AttributeID))
					.ToList();

			//attribute identifiers which belong to both lists
			List<string> attributeIdListIntersection =
				classAttributeList.Select(x => x.ID)
					.Intersect(answerList.Select(x => x.AttributeID))
					.Distinct()
					.ToList();


			var cacheIsDirty = answerCache.IsDirty;

			List<CSAnswers> output = new List<CSAnswers>();

			//attributes contained only in class attribute list should be created and initialized with default value
			foreach (var attributeId in attributeIdListClass)
			{
				var classAttributeDefinition = classAttributeList[attributeId];

				if (PortalHelper.IsPortalContext() && classAttributeDefinition.IsInternal
						&& string.IsNullOrEmpty(classAttributeDefinition.DefaultValue))
					continue;

				if (!classAttributeDefinition.IsActive)
					continue;

				CSAnswers answer = (CSAnswers)answerCache.CreateInstance();
				answer.AttributeID = classAttributeDefinition.ID;
				answer.RefNoteID = noteId;
				answer.Value = GetDefaultAnswerValue(classAttributeDefinition);
				if (classAttributeDefinition.ControlType == PX.CS.AttributeControlType.CheckBox)
				{
					bool value;
					if (bool.TryParse(answer.Value, out value))
						answer.Value = Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
					else if (answer.Value == null)
						answer.Value = 0.ToString();
				}

				answer.IsRequired = classAttributeDefinition.Required;
				answer.NotInClass = classAttributeDefinition.NotInClass;


				Dictionary<string, object> keys = new Dictionary<string, object>();
				foreach (string key in answerCache.Keys.ToArray())
				{
					keys[key] = answerCache.GetValue(answer, key);
				}

				answerCache.Locate(keys);

				answer = (CSAnswers)(answerCache.Locate(answer) ?? answerCache.Insert(answer));

				if (PortalHelper.IsPortalContext() && classAttributeDefinition.IsInternal)
					continue;

				output.Add(answer);
			}

			//attributes belonging to both lists should be selected from CSAnswers cache/table with and additional IsRequired check against class definition
			foreach (CSAnswers answer in answerList.Where(x => attributeIdListIntersection.Contains(x.AttributeID)).ToList())
			{
				var classAttributeDefinition = classAttributeList[answer.AttributeID];

				if (PortalHelper.IsPortalContext() && classAttributeDefinition.IsInternal)
					continue;

				if (!classAttributeDefinition.IsActive)
					continue;

				if (answer.Value == null && classAttributeDefinition.ControlType == PX.CS.AttributeControlType.CheckBox)
					answer.Value = bool.FalseString;

				if (answer.IsRequired == null || classAttributeDefinition.Required != answer.IsRequired)
				{
					answer.IsRequired = classAttributeDefinition.Required;

					var fieldState = View.Cache.GetValueExt<CSAnswers.isRequired>(answer) as PXFieldState;
					var fieldValue = fieldState != null && ((bool?)fieldState.Value).GetValueOrDefault();

					answer.IsRequired = classAttributeDefinition.Required || fieldValue;
				}



				output.Add(answer);
			}

			answerCache.IsDirty = cacheIsDirty;

			output =
				output.OrderBy(
					x =>
						classAttributeList.Contains(x.AttributeID)
							? classAttributeList.IndexOf(x.AttributeID)
							: (x.Order ?? 0))
					.ThenBy(x => x.AttributeID)
					.ToList();

			short attributeOrder = 0;

			foreach (CSAnswers answer in output)
			{
				answer.Order = attributeOrder++;
				yield return answer;
			}
		}

		protected virtual void FieldUpdatingHandler(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			var row = e.Row as CSAnswers;

			if (row == null || row.AttributeID == null)
				return;

			var attr = CRAttribute.Attributes[row.AttributeID];
			if (attr == null)
				return;

			if (e.NewValue is DateTime v && attr.ControlType == PX.CS.AttributeControlType.Datetime)
			{
				e.NewValue = v.ToString(CSAttributeSelectorAttribute.AttributeDateTimeFormat, CultureInfo.InvariantCulture);
				return;
			}

			if (e.NewValue is decimal d && attr.ControlType == PX.CS.AttributeControlType.Number)
			{
				e.NewValue = Math.Round(d, attr.Precision, MidpointRounding.AwayFromZero);
				return;
			}

			if (e.NewValue is not string newValue)
				return;

			if (row.NotInClass.GetValueOrDefault() && e.NewValue != null)
			{
				var entity = new EntityHelper(_Graph).GetEntityRow(typeof(TEntity), row.RefNoteID);
				var (classId, classDescription) = GetClassIdAndDescription(entity);
				sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
					new PXSetPropertyException(MessagesNoPrefix.AttributeNotFoundInClass, row.AttributeID, classDescription));
			}

			switch (attr.ControlType)
			{
				case PX.CS.AttributeControlType.CheckBox:
					{
						if (bool.TryParse(newValue, out bool value))
						{
							e.NewValue = Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
						}
						else if (newValue != "0" && newValue != "1")
						{
							sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
								new PXSetPropertyException(
									MessagesNoPrefix.CbApi_Attributes_CheckboxAttributeDoesntSupportSpecifiedValue,
									row.AttributeID));
						}
						break;
					}
				case PX.CS.AttributeControlType.Number:
					{
						if (decimal.TryParse(newValue, out decimal dc))
						{
							e.NewValue = Math.Round(dc, attr.Precision, MidpointRounding.AwayFromZero);
						}
						else
						{
							sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
								new PXSetPropertyException(
									MessagesNoPrefix.CbApi_Attributes_NumberAttributeDoesntSupportSpecifiedValue,
									row.AttributeID));
						}
						break;
					}
				case PX.CS.AttributeControlType.Datetime:
					{
						if (sender.Graph.IsMobile)
						{
							newValue = newValue.Replace("Z", "");
						}
						if (DateTime.TryParse(newValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
						{
							e.NewValue = dt.ToString(CSAttributeSelectorAttribute.AttributeDateTimeFormat, CultureInfo.InvariantCulture);
						}
						else
						{
							sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
								new PXSetPropertyException(
									MessagesNoPrefix.CbApi_Attributes_DatetimeAttributeDoesntSupportSpecifiedValue,
									row.AttributeID));
						}
						break;
					}
				case PX.CS.AttributeControlType.MultiSelectCombo:
					{
						if (newValue.IsNullOrEmpty())
						{
							break;
						}

						var parts = newValue.Split(new[] { SystemConstants.MultiSelectValuesDelimiterCharacter }, StringSplitOptions.RemoveEmptyEntries);
						foreach (var part in parts)
						{
							if (attr.Values.Find(a => string.Equals(a.ValueID, part, StringComparison.OrdinalIgnoreCase)) == null)
							{
								sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
									new PXSetPropertyException(
										MessagesNoPrefix.CbApi_Attributes_MultiComboboxAttributeDoesntSupportSpecifiedValue,
										row.AttributeID));
								break;
							}
						}
						break;
					}
				case PX.CS.AttributeControlType.Combo:
					{
						var atValue = attr.Values.Find(a => string.Equals(a.ValueID.TrimEnd(), newValue.TrimEnd(), StringComparison.OrdinalIgnoreCase));
						if (atValue == null)
							atValue = attr.Values.Find(a => string.Equals(a.Description, newValue, StringComparison.OrdinalIgnoreCase));
						if (atValue != null)
							e.NewValue = atValue.ValueID;
						else
							sender.RaiseExceptionHandling<CSAnswers.value>(row, newValue,
								new PXSetPropertyException(
									MessagesNoPrefix.CbApi_Attributes_ComboboxAttributeDoesntSupportSpecifiedValue,
									row.AttributeID));
						break;
					}
			}
		}

		protected virtual void FieldSelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			var row = (CSAnswers)e.Row;
			if (row == null)
				return;

			var question = CRAttribute.Attributes[row.AttributeID]?.ToPlatformAttribute();

			e.ReturnState = PX.CS.KeyValueHelper.MakeFieldState(question, nameof(CSAnswers.value), e.ReturnState, row.IsRequired == true ? 1 : -1, answerValue: row.Value);

			if (question?.ControlType == PX.CS.AttributeControlType.MultiSelectCombo && sender.Graph.IsContractBasedAPI && e.ReturnValue is string values && e.ReturnState is PXStringState strState)
			{
				// export engige shows multiselect as internal values list,
				// but here it is just representation
				// have to build it explicitly
				e.ReturnValue = string.Join(", ",
					values.Split(',').Select(i =>
					{
						int index = Array.IndexOf(strState.AllowedValues, i.Trim());
						if (index >= 0)
							return strState.AllowedLabels[index];
						return i;
					}));
			}
			else if (question?.ControlType == PX.CS.AttributeControlType.CheckBox && e.ReturnValue is string strValue && int.TryParse(strValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
			{
				e.ReturnValue = intValue != 0;
			}

			if (e.ReturnState is PXFieldState)
			{
				var state = (PXFieldState)e.ReturnState;
				var errorState = sender.GetAttributes(row, typeof(CSAnswers.value).Name)
					.OfType<IPXInterfaceField>()
					.FirstOrDefault();
				if (errorState != null && errorState.ErrorLevel != PXErrorLevel.Undefined && !string.IsNullOrEmpty(errorState.ErrorText))
				{
					state.Error = errorState.ErrorText;
					state.ErrorLevel = errorState.ErrorLevel;
				}

				string category = (string)(sender.GetValueExt<CSAnswers.attributeCategory>(row) as PXFieldState)?.Value;
				state.Enabled = (category != CSAttributeGroup.attributeCategory.Variant);

				if (_Graph.IsContractBasedAPI)
				{
					// hide error from ValueDescription field
					state.ErrorLevel = PXErrorLevel.Undefined;
					state.Error = null;
					e.Cancel = true;
				}
			}
		}

		internal virtual void CbApiValueFieldSelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row is CSAnswers answer)
			{
				// set in FieldUpdating
				if (sender.GetAttributes<CSAnswers.value>(answer).OfType<PXUIFieldAttribute>().FirstOrDefault() is IPXInterfaceField uiField)
				{
					if (uiField.ErrorText != null)
					{
						e.ReturnState = PXFieldState.CreateInstance(uiField.ErrorValue, typeof(String),
							errorLevel: PXErrorLevel.Error,
							error: uiField.ErrorText);
					}
				}
				//if(e.ReturnValue is PXSetPropertyException ex)
				//{
				//	e.ReturnState = PXFieldState.CreateInstance(answer.Value, typeof(string),
				//		errorLevel: PXErrorLevel.Error,
				//		error: ex.Message);
				//}
				e.ReturnValue = answer.Value;

			}
		}

		internal virtual void CbApiAttributeIdFieldSelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row is CSAnswers answer)
				e.ReturnValue = answer.AttributeID;
		}

		protected virtual void AttrFieldSelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			PXUIFieldAttribute.SetEnabled<CSAnswers.attributeID>(sender, e.Row, false);
		}

		protected virtual void IsRequiredSelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			var row = e.Row as CSAnswers;
			var current = sender.Graph.Caches[typeof(TEntity)].Current;

			if (row == null || current == null)
				return;
			var currentNoteId = GetNoteId(current);

			if (e.ReturnValue != null || row.RefNoteID != currentNoteId)
				return;

			//when importing data - make all attributes nonrequired (otherwise import might fail)
			if (sender.Graph.IsImport)
			{
				e.ReturnValue = false;
				return;
			}

			var currentClassId = GetClassId(current);

			var attribute = CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(current), currentClassId)[row.AttributeID];

			if (attribute == null)
			{
				e.ReturnValue = false;
			}
			else
			{
				if (PortalHelper.IsPortalContext() && attribute.IsInternal)
					e.ReturnValue = false;
				else
					e.ReturnValue = attribute.Required;
			}
		}

		protected virtual void AttributeCategorySelectingHandler(PXCache sender, PXFieldSelectingEventArgs e)
		{
			var row = e.Row as CSAnswers;
			var current = sender.Graph.Caches[typeof(TEntity)].Current;

			if (row == null || current == null)
				return;
			var currentNoteId = GetNoteId(current);

			if (e.ReturnValue != null || row.RefNoteID != currentNoteId)
				return;

			var currentClassId = GetClassId(current);

			var attribute = CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(current), currentClassId)[row.AttributeID];

			e.ReturnValue = attribute?.AttributeCategory ?? CSAttributeGroup.attributeCategory.Attribute;
		}

		protected virtual void RowPersistingHandler(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (e.Operation != PXDBOperation.Insert && e.Operation != PXDBOperation.Update) return;

			var row = e.Row as CSAnswers;
			if (row == null) return;

			if (!row.RefNoteID.HasValue)
			{
				e.Cancel = true;
				RowPersistDeleted(sender, row);
			}
			else if (string.IsNullOrEmpty(row.Value) && row.IsActive == true)
			{
				CRAttribute.Attributes.TryGetValue(row.AttributeID, out var attribute);
				var mayNotBeEmpty = PXMessages.LocalizeFormatNoPrefix(ErrorMessages.FieldIsEmpty,
					sender.GetStateExt<CSAnswers.value>(null).With(_ => _ as PXFieldState).With(_ => _.DisplayName));
				if (row.IsRequired == true &&
					sender.RaiseExceptionHandling<CSAnswers.value>(e.Row, row.Value,
						new PXSetPropertyException(mayNotBeEmpty, PXErrorLevel.RowError, typeof(CSAnswers.value).Name))
						|| (attribute.ControlType.IsIn(PX.CS.AttributeControlType.Combo, PX.CS.AttributeControlType.MultiSelectCombo) && _Graph.IsContractBasedAPI && row.Value != null))
				{
					throw new PXRowPersistingException(typeof(CSAnswers.value).Name, row.Value, mayNotBeEmpty,
						typeof(CSAnswers.value).Name);
				}
				e.Cancel = true;
				if (sender.GetStatus(row) != PXEntryStatus.Inserted)
					RowPersistDeleted(sender, row);
			}

		}

		protected virtual void RowPersistDeleted(PXCache cache, object row)
		{
			try
			{
				cache.PersistDeleted(row);
				cache.SetStatus(row, PXEntryStatus.InsertedDeleted);
			}
			catch (PXLockViolationException)
			{
			}
			cache.ResetPersisted(row);
		}
		protected virtual void ReferenceRowDeletedHandler(PXCache sender, PXRowDeletedEventArgs e)
		{
			object row = e.Row;
			if (row == null) return;

			var noteId = GetNoteId(row);

			if (!noteId.HasValue) return;

			var answerCache = _Graph.Caches[typeof(CSAnswers)];
			var entityCache = _Graph.Caches[row.GetType()];

			List<CSAnswers> answerList;

			var status = entityCache.GetStatus(row);

			if (status == PXEntryStatus.Inserted || status == PXEntryStatus.InsertedDeleted)
			{
				answerList = answerCache.Inserted.Cast<CSAnswers>().Where(x => x.RefNoteID == noteId).ToList();
			}
			else
			{
				answerList = PXSelect<CSAnswers, Where<CSAnswers.refNoteID, Equal<Required<CSAnswers.refNoteID>>>>
					.Select(_Graph, noteId).FirstTableItems.ToList();
			}
			foreach (var answer in answerList)
				this.Cache.Delete(answer);
		}

		protected virtual void ReferenceRowPersistingHandler(PXCache sender, PXRowPersistingEventArgs e)
		{
			var row = e.Row;

			if (row == null) return;

			var answersCache = GetAnswers();

			var classId = GetClassId(row);

			CRAttribute.ClassAttributeList classAttributeList = new CRAttribute.ClassAttributeList();

			if (classId != null)
			{
				classAttributeList = CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(row), classId);
				classAttributeList.Where(_ => _.NotInClass)
					.Select(_ => _.ID)
					.ToList()
					.ForEach(_ => classAttributeList.Remove(_));
			}

			var emptyRequired = new List<string>();
			var noteID = (Guid?)sender.GetValue(row, nameof(INotable.NoteID));
			foreach (CSAnswers answer in answersCache.Cached.Cast<CSAnswers>().Where(x => x.RefNoteID.Equals(noteID)))
			{
				if (answer.IsRequired == null)
				{
					var state = View.Cache.GetValueExt<CSAnswers.isRequired>(answer) as PXFieldState;
					if (state != null)
						answer.IsRequired = state.Value as bool?;
				}

				if (e.Operation == PXDBOperation.Delete)
				{
					answersCache.Delete(answer);
				}
				else if (string.IsNullOrEmpty(answer.Value) && answer.IsRequired == true
					&& (!_Graph.UnattendedMode || ForceValidationInUnattendedMode))
				{
					CRAttribute.AttributeExt classAttributeDefinition;
					if (classAttributeList.TryGetValue(answer.AttributeID, out classAttributeDefinition)
						&& !classAttributeDefinition.IsActive)
					{
						continue;
					}

					var displayName = "";

					var attributeDefinition = CRAttribute.Attributes[answer.AttributeID];
					if (attributeDefinition != null)
						displayName = attributeDefinition.Description;

					emptyRequired.Add(displayName);
					var mayNotBeEmpty = PXMessages.LocalizeFormatNoPrefix(ErrorMessages.FieldIsEmpty, displayName);
					answersCache.RaiseExceptionHandling<CSAnswers.value>(answer, answer.Value,
						new PXSetPropertyException(mayNotBeEmpty, PXErrorLevel.RowError, typeof(CSAnswers.value).Name));
					PXUIFieldAttribute.SetError<CSAnswers.value>(answersCache, answer, mayNotBeEmpty);
				}
			}
			if (emptyRequired.Count > 0)
			{
				var errors = new Dictionary<string, string>();
				string innerExceptionText = PXMessages.LocalizeFormatNoPrefix(Messages.RequiredAttributesAreEmpty, string.Join(", ", emptyRequired.Select(s => string.Format("'{0}'", s))));
				if (_Graph.IsContractBasedAPI)
				{
					errors.Add("1", innerExceptionText);
					throw new PXOuterException(errors, _Graph.GetType(), row,
						Messages.RequiredAttributesAreEmpty,
						string.Join(", ", emptyRequired.Select(s => string.Format("'{0}'", s))));
				}
				else
					throw new PXException(innerExceptionText);
			}
		}

		protected virtual void ReferenceRowUpdatingHandler(PXCache sender, PXRowUpdatingEventArgs e)
		{
			var row = e.Row;
			var newRow = e.NewRow;

			if (row == null || newRow == null)
				return;

			var rowNoteId = GetNoteId(row);

			var rowClassId = GetClassId(row);
			var newRowClassId = GetClassId(newRow);

			if (string.Equals(rowClassId, newRowClassId, StringComparison.InvariantCultureIgnoreCase))
			{
				// SelectInternal fills Answers caches...
				// but this line is called more than one time from cb api
				// so need to execute it only ones
				if (_Graph.IsContractBasedAPI
					&& !_Graph.Caches[typeof(CSAnswers)].Inserted.Any_())
					SelectInternal(newRow).ToList();

				return;
			}
			else if (_Graph.IsContractBasedAPI)
			{
				// workaround to clear cache if class wasn't default
				// (reverts SelectInternal above in previous call, because first call happens with default class)
				// otherwise it will not fill required attributes
				// AC-130095
				_Graph.Caches[typeof(CSAnswers)].Clear();
			}

			var newAttrList = new HashSet<string>();

			if (newRowClassId != null)
			{
				foreach (var attr in CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(newRow), newRowClassId))
				{
					newAttrList.Add(attr.ID);
				}
			}
			var relatedEntityTypes =
				sender.GetAttributesOfType<CRAttributesFieldAttribute>(newRow, null).FirstOrDefault()?.RelatedEntityTypes;

			PXGraph entityGraph = new PXGraph();
			var entityHelper = new EntityHelper(entityGraph);

			if (relatedEntityTypes != null)
				foreach (var classField in relatedEntityTypes)
				{
					object entity = entityHelper.GetEntityRow(classField.DeclaringType, rowNoteId);
					if (entity == null) continue;
					string entityClass = (string)entityGraph.Caches[classField.DeclaringType].GetValue(entity, classField.Name);
					if (entityClass == null) continue;
					CRAttribute.EntityAttributes(classField.DeclaringType, entityClass)
						.Where(x => !newAttrList.Contains(x.ID)).Select(x => x.ID)
						.ForEach(x => newAttrList.Add(x));
				}

			foreach (CSAnswers answersRow in
				PXSelect<CSAnswers,
					Where<CSAnswers.refNoteID, Equal<Required<CSAnswers.refNoteID>>>>
					.SelectMultiBound(sender.Graph, null, rowNoteId))
			{
				var copy = PXCache<CSAnswers>.CreateCopy(answersRow);
				View.Cache.Delete(answersRow);
				if (newAttrList.Contains(copy.AttributeID))
				{
					string rowDefaultValue =
						CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(row), rowClassId)
							.Where(x => x.ID == copy.AttributeID && x.IsActive == true)
							.FirstOrDefault()
							?.DefaultValue;
					if (string.Equals(rowDefaultValue, copy.Value, StringComparison.InvariantCultureIgnoreCase))
					{
						string newDefaultValue =
						CRAttribute.EntityAttributes(GetEntityTypeFromAttribute(newRow), newRowClassId)
							.Where(x => x.ID == copy.AttributeID && x.IsActive == true)
							.FirstOrDefault()
							?.DefaultValue;
						copy.Value = newDefaultValue;
					}
					View.Cache.Insert(copy);
				}
			}

			if (newRowClassId != null)
				SelectInternal(newRow).ToList();

			sender.IsDirty = true;
		}

		protected virtual void RowInsertedHandler(PXCache sender, PXRowInsertedEventArgs e)
		{
			if (sender != null && sender.Graph != null && !sender.Graph.IsImport)
				SelectInternal(e.Row).ToList();
		}

		public void CopyAttributes(PXGraph destGraph, object destination, PXGraph srcGraph, object source, bool copyAll)
		{
			if (destination == null || source == null)
			{
				return;
			}

			var sourceAttributes = SelectInternal(srcGraph, source).RowCast<CSAnswers>().ToList();
			var targetAttributes = SelectInternal(destGraph, destination).RowCast<CSAnswers>().ToList();

			var answerCache = _Graph.Caches<CSAnswers>();

			foreach (var targetAttribute in targetAttributes)
			{
				var sourceAttr = sourceAttributes.SingleOrDefault(x => x.AttributeID == targetAttribute.AttributeID);

				if (sourceAttr == null
					|| string.IsNullOrEmpty(sourceAttr.Value)
					|| sourceAttr.Value == targetAttribute.Value)
				{
					continue;
				}

				if (string.IsNullOrEmpty(targetAttribute.Value) || copyAll)
				{
					var answer = PXCache<CSAnswers>.CreateCopy(targetAttribute);
					answer.Value = sourceAttr.Value;
					answerCache.Update(answer);
				}
			}
		}

		protected virtual void CopyAttributes(object destination, object source, bool copyall)
		{
			if (destination == null || source == null) return;

			var sourceAttributes = SelectInternal(source).RowCast<CSAnswers>().ToList();
			var targetAttributes = SelectInternal(destination).RowCast<CSAnswers>().ToList();

			var answerCache = _Graph.Caches<CSAnswers>();


			foreach (var targetAttribute in targetAttributes)
			{
				var sourceAttr = sourceAttributes.SingleOrDefault(x => x.AttributeID == targetAttribute.AttributeID);

				if (sourceAttr == null || string.IsNullOrEmpty(sourceAttr.Value) ||
					sourceAttr.Value == targetAttribute.Value)
					continue;

				if (string.IsNullOrEmpty(targetAttribute.Value) || copyall)
				{
					var answer = PXCache<CSAnswers>.CreateCopy(targetAttribute);
					answer.Value = sourceAttr.Value;
					answerCache.Update(answer);
				}
			}
		}

		public void CopyAllAttributes(object row, object src)
		{
			CopyAttributes(row, src, true);
		}

		public void CopyAttributes(object row, object src)
		{
			CopyAttributes(row, src, false);
		}

		protected virtual string GetDefaultAnswerValue(CRAttribute.AttributeExt attr)
		{
			return attr.DefaultValue;
		}

		protected virtual string GetSelectInternalExceptionMessage()
		{
			return Messages.AttributeNotValid;
		}
	}

	#endregion

	#region CRAttributeSourceList

	public class CRAttributeSourceList<TReference, TSourceField> : CRAttributeList<TReference>
		where TReference : class, IBqlTable, new()
		where TSourceField : IBqlField
	{
		public CRAttributeSourceList(PXGraph graph)
			: base(graph)
		{
			_Graph.FieldUpdated.AddHandler<TSourceField>(ReferenceSourceFieldUpdated);
		}


		private object _AttributeSource;

		protected object AttributeSource
		{
			get
			{
				var cache = _Graph.Caches<TReference>();

				var noteFieldName = EntityHelper.GetNoteField(typeof(TReference));

				if (_AttributeSource == null ||
					GetNoteId(_AttributeSource) != (Guid?)cache.GetValue(cache.Current, noteFieldName))
				{
					_AttributeSource = PXSelectorAttribute.Select<TSourceField>(cache, cache.Current);
				}
				return _AttributeSource;
			}
		}

		protected override string GetDefaultAnswerValue(CRAttribute.AttributeExt attr)
		{
			if (AttributeSource == null)
				return base.GetDefaultAnswerValue(attr);

			var sourceNoteId = GetNoteId(AttributeSource);

			var answers =
				PXSelect<CSAnswers, Where<CSAnswers.refNoteID, Equal<Required<CSAnswers.refNoteID>>>>.Select(_Graph, sourceNoteId);

			foreach (CSAnswers answer in answers)
			{
				if (answer.AttributeID == attr.ID && !string.IsNullOrEmpty(answer.Value))
					return answer.Value;
			}

			return base.GetDefaultAnswerValue(attr);
		}

		protected void ReferenceSourceFieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CopyAttributes(e.Row, AttributeSource);
		}
	}
	#endregion

	#region CRLastNameDefaultAttribute

	internal sealed class CRLastNameDefaultAttribute : PXEventSubscriberAttribute, IPXRowPersistingSubscriber
	{
		public void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			var contactType = sender.GetValue(e.Row, typeof(Contact.contactType).Name);
			var val = sender.GetValue(e.Row, _FieldOrdinal) as string;
			if (contactType != null && contactType.Equals(ContactTypesAttribute.Person) && string.IsNullOrWhiteSpace(val))
			{
				if (sender.RaiseExceptionHandling(_FieldName, e.Row, null, new PXSetPropertyKeepPreviousException(PXMessages.LocalizeFormat(ErrorMessages.FieldIsEmpty, $"[{_FieldName}]"))))
				{
					throw new PXRowPersistingException(_FieldName, null, ErrorMessages.FieldIsEmpty, _FieldName);
				}
			}
		}
	}

	#endregion

	#region CRContactBAccountDefaultAttribute

	internal sealed class CRContactBAccountDefaultAttribute : PXEventSubscriberAttribute, IPXRowInsertingSubscriber, IPXRowUpdatingSubscriber, IPXRowPersistingSubscriber, IPXRowPersistedSubscriber
	{
		private Dictionary<object, object> _persistedItems;

		public override void CacheAttached(PXCache sender)
		{
			_persistedItems = new Dictionary<object, object>();
			sender.Graph.RowPersisting.AddHandler(typeof(BAccount), SourceRowPersisting);
		}

		public void RowInserting(PXCache sender, PXRowInsertingEventArgs e)
		{
			SetDefaultValue(sender, e.Row);
		}

		public void RowUpdating(PXCache sender, PXRowUpdatingEventArgs e)
		{
			SetDefaultValue(sender, e.Row);
		}

		private void SetDefaultValue(PXCache sender, object row)
		{
			if (IsLeadOrPerson(sender, row)) return;

			var val = sender.GetValue(row, _FieldOrdinal);
			if (val != null) return;

			PXCache cache = sender.Graph.Caches[typeof(BAccount)];
			if (cache.Current != null)
			{
				var newValue = cache.GetValue(cache.Current, typeof(BAccount.bAccountID).Name);
				sender.SetValue(row, _FieldOrdinal, newValue);
			}
		}

		public void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (IsLeadOrPerson(sender, e.Row)) return;

			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert && true ||
				(e.Operation & PXDBOperation.Command) == PXDBOperation.Update && true)
			{
				object key = sender.GetValue(e.Row, _FieldOrdinal);
				if (key != null)
				{
					object parent;
					if (_persistedItems.TryGetValue(key, out parent))
					{
						key = sender.Graph.Caches[typeof(BAccount)].GetValue(parent, typeof(BAccount.bAccountID).Name);
						sender.SetValue(e.Row, _FieldOrdinal, key);
						if (key != null)
						{
							_persistedItems[key] = parent;
						}
					}
				}
			}
			if (((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert && true ||
				 (e.Operation & PXDBOperation.Command) == PXDBOperation.Update && true) &&
				sender.GetValue(e.Row, _FieldOrdinal) == null)
			{
				throw new PXRowPersistingException(_FieldName, null, PXMessages.LocalizeFormatNoPrefixNLA(Messages.EmptyValueErrorFormat, _FieldName));
			}
		}

		public void RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			if (IsLeadOrPerson(sender, e.Row)) return;

			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert && e.TranStatus == PXTranStatus.Aborted)
			{
				object key = sender.GetValue(e.Row, _FieldOrdinal);
				if (key != null)
				{
					object parent;
					if (_persistedItems.TryGetValue(key, out parent))
					{
						var sourceField = typeof(BAccount.bAccountID).Name;
						sender.SetValue(e.Row, _FieldOrdinal, sender.Graph.Caches[typeof(BAccount)].GetValue(parent, sourceField));
					}
				}
			}
		}

		private void SourceRowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (IsLeadOrPerson(sender, e.Row)) return;

			var sourceField = typeof(BAccount.bAccountID).Name;
			object key = sender.GetValue(e.Row, sourceField);
			if (key != null)
				_persistedItems[key] = e.Row;
		}

		private bool IsLeadOrPerson(PXCache sender, object row)
		{
			var contactType = sender.GetValue(row, typeof(Contact.contactType).Name);
			return contactType != null &&
				(contactType.Equals(ContactTypesAttribute.Lead) ||
					contactType.Equals(ContactTypesAttribute.Person));
		}
	}

	#endregion

	#region BAccountType Attribute
	public class BAccountType
	{
		public static Dictionary<string, string> BAccountTypes = new Dictionary<string, string>()
		{
			{ VendorType, Messages.VendorType },
			{ CustomerType, Messages.CustomerType },
			{ CombinedType, Messages.CombinedType },
			{ ProspectType, Messages.ProspectType },
			{ BranchType, Messages.BranchType },
			{ EmployeeType, Messages.EmployeeType },
			{ EmpCombinedType, Messages.EmpCombinedType },
			{ OrganizationType, Messages.OrganizationType },
		};
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { VendorType, CustomerType, CombinedType, ProspectType, BranchType },
				new string[] { Messages.VendorType, Messages.CustomerType, Messages.CombinedType, Messages.ProspectType, Messages.BranchType })
			{; }

			public override void CacheAttached(PXCache sender)
			{
				if (!sender.Graph.IsContractBasedAPI)
				{
					_AllowedLabels = new[] { Messages.VendorType, Messages.CustomerType, Messages.CombinedType, Messages.BusinessAccountType, Messages.BranchType };
					_NeutralAllowedLabels = _AllowedLabels;
				}
				base.CacheAttached(sender);
			}
		}

		public class SalesPersonTypeListAttribute : PXStringListAttribute
		{
			public SalesPersonTypeListAttribute()
				: base(
				new string[] { VendorType, EmployeeType },
				new string[] { Messages.VendorType, Messages.EmployeeType })
			{; }
		}

		public const string VendorType = "VE";
		public const string CustomerType = "CU";
		public const string CombinedType = "VC";
		public const string EmployeeType = "EP";
		public const string EmpCombinedType = "EC";
		public const string ProspectType = "PR";
		[Obsolete(Common.Messages.FieldIsObsoleteRemoveInAcumatica8)]
		public const string CompanyType = "CP";
		public const string BranchType = "CP";
		public const string OrganizationType = "OR";
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2020R2)]
		public const string OrganizationBranchCombinedType = "OB";

		public static bool ActsAsVendor(string bAccountType)
		{
			return (bAccountType == VendorType || bAccountType == CombinedType || bAccountType == EmployeeType || bAccountType == EmpCombinedType);
		}
		public static bool ActsAsCustomer(string bAccountType)
		{
			return (bAccountType == CustomerType || bAccountType == CombinedType || bAccountType == EmpCombinedType);
		}

		public class vendorType : PX.Data.BQL.BqlString.Constant<vendorType>
		{
			public vendorType() : base(VendorType) {; }
		}
		public class customerType : PX.Data.BQL.BqlString.Constant<customerType>
		{
			public customerType() : base(CustomerType) {; }
		}
		public class combinedType : PX.Data.BQL.BqlString.Constant<combinedType>
		{
			public combinedType() : base(CombinedType) {; }
		}
		public class employeeType : PX.Data.BQL.BqlString.Constant<employeeType>
		{
			public employeeType() : base(EmployeeType) {; }
		}
		public class empCombinedType : PX.Data.BQL.BqlString.Constant<empCombinedType>
		{
			public empCombinedType() : base(EmpCombinedType) {; }
		}
		public class prospectType : PX.Data.BQL.BqlString.Constant<prospectType>
		{
			public prospectType() : base(ProspectType) {; }
		}

		[Obsolete(Common.Messages.FieldIsObsoleteRemoveInAcumatica8)]
		public class companyType : PX.Data.BQL.BqlString.Constant<companyType>
		{
			public companyType() : base(CompanyType) { }
		}

		public class branchType : PX.Data.BQL.BqlString.Constant<branchType>
		{
			public branchType() : base(BranchType) {; }
		}
		public class organizationType : PX.Data.BQL.BqlString.Constant<organizationType>
		{
			public organizationType() : base(OrganizationType) {; }
		}
	}
	#endregion

	#region IActivityMaint

	public interface IActivityMaint
	{
		void CancelRow(CRActivity row);
		void CompleteRow(CRActivity row);
	}

	#endregion

	#region SelectContactEmailSync

	public class SelectContactEmailSyncBase<TCommand> : PXSelectBase<Contact, SelectContactEmailSyncBase<TCommand>.Config>
		where TCommand : BqlCommand, new()
	{
		public class Config : IViewConfig
		{
			public BqlCommand GetCommand() => new TCommand();
			public Boolean IsReadOnly => false;
		}

		public SelectContactEmailSyncBase(PXGraph graph, Delegate handler)
			: base(graph, handler)
		{
			AddFieldUpdatedHandlers();
		}

		public SelectContactEmailSyncBase(PXGraph graph) : base(graph)
		{
			AddFieldUpdatedHandlers();
		}

		private void AddFieldUpdatedHandlers()
		{
			_Graph.FieldUpdated.AddHandler(typeof(Contact), typeof(Contact.eMail).Name, FieldUpdated<Contact.eMail, Users.email>);
			_Graph.FieldUpdated.AddHandler(typeof(Contact), typeof(Contact.firstName).Name, FieldUpdated<Contact.firstName, Users.firstName>);
			_Graph.FieldUpdated.AddHandler(typeof(Contact), typeof(Contact.lastName).Name, FieldUpdated<Contact.lastName, Users.lastName>);
		}

		protected virtual void FieldUpdated<TSrcField, TDstField>(PXCache sender, PXFieldUpdatedEventArgs e)
			where TSrcField : IBqlField
			where TDstField : IBqlField
		{
			Contact row = (Contact)e.Row;

			if (row.UserID == null)
				return;

			Users user = PXSelect<Users, Where<Users.pKID, Equal<Current<Contact.userID>>>>.SelectSingleBound(_Graph, new object[] { row });
			if (user != null)
			{
				PXCache usercache = _Graph.Caches[typeof(Users)];
				usercache.SetValue<TDstField>(user, sender.GetValue<TSrcField>(row));
				usercache.Update(user);
			}
		}
	}

	public class SelectContactEmailSync<TWhere> : SelectContactEmailSyncBase<Select<Contact, TWhere>>
	where TWhere : IBqlWhere, new()
	{
		public new class Config : IViewConfig
		{
			public BqlCommand GetCommand() => new Select<Contact, TWhere>();
			public Boolean IsReadOnly => false;
		}

		public SelectContactEmailSync(PXGraph graph, Delegate handler)
			: base(graph, handler)
		{
		}

		public SelectContactEmailSync(PXGraph graph) : base(graph)
		{
		}

		protected override void FieldUpdated<TSrcField, TDstField>(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			base.FieldUpdated<TSrcField, TDstField>(sender, e);
		}
	}

	#endregion

	#region WhereEqualNotNull

	public class WhereEqualNotNull<TField, TFieldCurrent> : IBqlWhere
			where TField : IBqlOperand
			where TFieldCurrent : IBqlField
	{
		private IBqlCreator whereEqual = new Where<TField, Equal<Current2<TFieldCurrent>>>();
		private IBqlCreator whereNull = new Where<Current2<TFieldCurrent>, IsNull>();

		private Type cacheType;

		public WhereEqualNotNull()
		{
			cacheType = typeof(TFieldCurrent).DeclaringType;
		}

		private IBqlCreator GetWhereClause(PXCache cache)
		{
			return cache?.GetValue<TFieldCurrent>(cache.Current) == null ? whereNull : whereEqual;
		}

		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection)
		{
			var clause = GetWhereClause(graph?.Caches[cacheType]);
			return clause.AppendExpression(ref exp, graph, info, selection);
		}

		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
		{
			var clause = GetWhereClause(cache?.Graph.Caches[cacheType]);
			clause.Verify(cache, item, pars, ref result, ref value);
		}
	}

	#endregion
}
