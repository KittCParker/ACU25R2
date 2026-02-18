#nullable enable
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS.Services.WorkTimeCalculation;
using System;
using PX.Data.BQL;
using PX.Objects.CS;
using System.Data.SqlTypes;
using System.Linq;

namespace PX.Objects.CR.Extensions.CRCaseCommitments
{
	/// <summary>
	/// The graph extension that calculates <see cref="CR.CRCaseCommitments">case commitments</see> for related activities.
	/// </summary>
	/// <typeparam name="TGraph">The base graph</typeparam>
	/// <typeparam name="TActivity">The type of the activity</typeparam>
	public abstract class CRCaseCommitmentsExt<TGraph, TActivity> : CRCaseCommitmentsExt<TGraph>
		where TGraph : PXGraph
		where TActivity : CRActivity, new()
	{
		#region Methods

		/// <summary>
		/// Calculates <see cref="CR.CRCaseCommitments">commitments</see> for the <see cref="CRCase">case</see> that is related to the provided <paramref name="activity"/>.
		/// If the provided activity is not related to any case, no commitments are calculated.
		/// </summary>
		/// <param name="activity">An activity</param>
		public virtual void TryCalculateCommitmentsForRelatedCase(TActivity? activity)
		{
			if (activity == null)
				return;

			activity = PXCache<TActivity>.CreateCopy(activity);

			if (activity.RefNoteIDType == typeof(CRCase).FullName
				&& activity.RefNoteID is { } refNoteID
				&& new EntityHelper(Base).GetEntityRow(typeof(CRCase), refNoteID) is CRCase @case)
			{
				if (activity.Application.Equals(PXActivityApplicationAttribute.System))
				{
					var caseClass = CRCaseClass.PK.Find(Base, @case.CaseClassID);
					if (caseClass.IncludeSystemActivitiesResponseTimeCalculation == false)
						return;
				}

				var solutionProvided = SetSolutionProvidedForRelatedCaseIfNeeded(activity, @case);

				var dto = ReadCaseCommitmentsDto(@case);

				if (dto.Commitments is null)
				{
					EnsureCaseCommitmentsExists(dto.Case);

					var caseCommitmentsCurrent = CaseCommitments?.Current;

					if (caseCommitmentsCurrent != null)
					{
						caseCommitmentsCurrent.CaseCD = dto.Case.CaseCD;

						Base.Caches<CR.CRCaseCommitments>().Insert(caseCommitmentsCurrent);
						Base.Caches<CR.CRCaseCommitments>().PersistInserted(caseCommitmentsCurrent);

						dto = ReadCaseCommitmentsDto(dto.Case);
					}
				}

				if (CalculateCaseCommitments(dto))
				{
					PersistCaseCommitments(dto.Commitments);
					PersistCommitmentsForRelatedActivities(dto);
				}

				if (solutionProvided)
					PersistCase(@case);

				if (UpdateActivityResponsesIfNeeded(dto, activity))
				{
					PersistUpdatedActivityResponses(activity);
				}

				PersistUpdatedResponseNoteIDForRelatedActivities(activity, dto);
			}
		}

		/// <exclude/>
		public virtual void PersistCase(CRCase @case)
		{
			// ? Do we need this in Cache? Or PXDB.Update will suit better?
			var cache = Base.Caches<CRCase>();
			cache.Update(@case);
			cache.PersistUpdated(@case);
			cache.Persisted(false);
			cache.Clear();
		}

		/// <exclude/>
		public virtual bool PersistUpdatedActivityResponses(TActivity activity)
		{
			return PXDatabase.Update<CRActivity>(
				new PXDataFieldRestrict<CR.CRActivity.noteID>(PXDbType.UniqueIdentifier, null, activity.NoteID, PXComp.EQ),
				new PXDataFieldAssign<CR.CRActivity.responseDueDateTime>(activity.ResponseDueDateTime),
				new PXDataFieldAssign<CR.CRActivity.responseActivityNoteID>(activity.ResponseActivityNoteID)
			);
		}

		// hack: reread from database
		/// <exclude/>
		public virtual void ActualizeActivity(TActivity activity)
		{
			// no need for outgoing activity
			if (activity.Incoming is not true)
				return;

			var resp = Base.Select<CRActivity>()
				.Where(a => a.NoteID == activity.NoteID)
				.Select(a => new { a.ResponseActivityNoteID, a.ResponseDueDateTime })
				.FirstOrDefault();

			if (resp != null)
			{
				activity.ResponseActivityNoteID = resp.ResponseActivityNoteID;
				activity.ResponseDueDateTime    = resp.ResponseDueDateTime;
			}
		}

		/// <exclude/>
		public virtual TActivity? TryGetActivity() => (TActivity)Base.Caches[typeof(TActivity)].Current;

		/// <exclude/>
		public virtual bool SetSolutionProvidedForRelatedCaseIfNeeded(TActivity? activity, CRCase caseEntity)
		{
			if (activity is { ProvidesCaseSolution: true, UIStatus: ActivityStatusListAttribute.Completed }
				&& caseEntity is { SolutionActivityNoteID: null })
			{
				caseEntity.SolutionActivityNoteID = activity.NoteID;
				return true;
			}

			return false;
		}

		/// <exclude/>
		public virtual bool PersistUpdatedResponseNoteIDForRelatedActivities(TActivity activity, CaseCommitmentsDto dto)
		{
			if (dto.SeverityTime?.TrackResponseTime is not true || activity.UIStatus != ActivityStatusListAttribute.Completed)
				return false;

			return PXDatabase.Update<CRActivity>(
				new PXDataFieldRestrict<CR.CRActivity.refNoteID>(dto.Case.NoteID),
				new PXDataFieldRestrict<CR.CRActivity.incoming>(activity.Outgoing),
				new PXDataFieldRestrict<CR.CRActivity.responseActivityNoteID>(PXDbType.UniqueIdentifier, null, null, PXComp.ISNULL),
				new PXDataFieldRestrict<CR.CRActivity.noteID>(PXDbType.UniqueIdentifier, null, activity.NoteID, PXComp.NE), 
				new PXDataFieldAssign<CR.CRActivity.responseActivityNoteID>(activity.NoteID));
		}

		// return - should persist or not
		/// <exclude/>
		public virtual bool UpdateActivityResponsesIfNeeded(CaseCommitmentsDto dto, TActivity activity)
		{
			if (dto.SeverityTime?.TrackResponseTime is not true || activity.Incoming is not true)
				return false;

			var outgoingDate = dto.ActivityStatistics?.LastOutgoingActivityDate ?? DateTime.MinValue;
			var oldValues = (activity.ResponseDueDateTime, activity.ResponseActivityNoteID);
			if (outgoingDate >= activity.CompletedDate)
			{
				activity.ResponseDueDateTime = null;
				activity.ResponseActivityNoteID = dto.ActivityStatistics?.LastOutgoingActivityNoteID;
			}
			else
			{
				activity.ResponseDueDateTime = dto.Commitments.ResponseDueDateTime;
				activity.ResponseActivityNoteID = null;
			}
			return oldValues != (activity.ResponseDueDateTime, activity.ResponseActivityNoteID);
		}

		#endregion

		#region Events

		// optimization to remove extra calls to db, because we don't change status here
		[PXDBDate]
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		protected virtual void _(Events.CacheAttached<CRCase.statusDate> e) { }

		// optimization to remove extra calls to db, because we don't change status here
		[PXDBInt]
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		protected virtual void _(Events.CacheAttached<CRCase.statusRevision> e) { }
		
		public virtual void _(Events.RowPersisted<TActivity> e)
		{
			if (e.Row == null) return;


			if (e.TranStatus == PXTranStatus.Open)
			{
				// Acuminator disable once PX1043 SavingChangesInEventHandlers [expected]
				// Acuminator disable once PX1073 ExceptionsInRowPersisted [expected]
				TryCalculateCommitmentsForRelatedCase(e.Row);
			}
			else  if (e.TranStatus == PXTranStatus.Completed)
			{
				ActualizeActivity(e.Row);
			}
		}

		#endregion
	}

	/// <summary>
	/// The base extension used to calculate <see cref="CR.CRCaseCommitments">case commitments</see> for related entities.
	/// </summary>
	/// <typeparam name="TGraph">Graph.</typeparam>
	public abstract class CRCaseCommitmentsExt<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		#region Views

		public SelectFrom<CRPMTimeActivity>
			.Where<CRPMTimeActivity.refNoteID.IsEqual<@P.AsGuid>
				.And<CRPMTimeActivity.completedDate.IsGreaterEqual<@P.AsDateTime>>
				.And<CRPMTimeActivity.incoming.IsEqual<True>>
				.And<CRPMTimeActivity.isPrivate.IsNotEqual<True>>>
			.OrderBy<CRPMTimeActivity.completedDate.Asc>
			.View
			FirstUnansweredActivity = null!; // hack: unless required is implemented

		[PXViewName(Messages.CaseCommitments)]
		public SelectFrom<CR.CRCaseCommitments>
			.Where<CR.CRCaseCommitments.FK.Case.SameAsCurrent>
			.View?
			CaseCommitments;

		#endregion

		#region Methods

		/// <exclude/>
		protected static bool IsExtensionActive() => PXAccess.FeatureInstalled<FeaturesSet.caseCommitmentsTracking>();

		/// <summary>
		/// Calculates <see cref="CR.CRCaseCommitments">commitments</see> for the related <see cref="CRCase">case</see>.
		/// </summary>
		/// <param name="dto">The set of items required for calculation.
		/// The <see cref="CaseCommitmentsDto.Commitments"/> value will be updated after the method has been executed.</param>
		/// <returns><see langword="true"/> if commitments have been calculated; otherwise returns <see langword="false"/>.</returns>
		public virtual bool CalculateCaseCommitments(CaseCommitmentsDto dto)
		{
			var unchangedCommitments = PXCache<CR.CRCaseCommitments>.CreateCopy(dto.Commitments);

			CalculateInitialResponseTime(dto);
			CalculateResponseTime(dto);
			CalculateResolutionTime(dto);

			var cache = Base.Caches<CR.CRCaseCommitments>();
			var changed = cache
				.ObjectsEqual<
					CR.CRCaseCommitments.resolutionDueDateTime,
					CR.CRCaseCommitments.responseDueDateTime,
					CR.CRCaseCommitments.initialResponseDueDateTime>(
				unchangedCommitments, dto.Commitments) is false;

			if (changed)
			{
				dto.Commitments = cache.Update(dto.Commitments);
			}

			return changed;
		}

		/// <exclude/>
		public virtual bool PersistCommitmentsForRelatedActivities(CaseCommitmentsDto dto)
		{
			var (_, caseCommitments, _, activityStatistics, caseSeverityClass, _) = dto;

			if (caseSeverityClass?.TrackResponseTime is not true)
				return false;

			DateTime? responseDueDateTime = TryConvertTime(caseCommitments.ResponseDueDateTime);
			DateTime? lastOutgoingActivity = TryConvertTime(activityStatistics?.LastOutgoingActivityDate) ?? SqlDateTime.MinValue.Value;

			return PXDatabase.Update<CRActivity>(
				new PXDataFieldRestrict<CRActivity.refNoteID>(dto.Case.NoteID),
				new PXDataFieldRestrict<CRActivity.incoming>(true),
				new PXDataFieldRestrict<CRActivity.completedDate>(PXDbType.DateTime, null, lastOutgoingActivity, PXComp.GE),
				new PXDataFieldAssign<CRActivity.responseDueDateTime>(responseDueDateTime));

			static DateTime? TryConvertTime(DateTime? dt)
			{
				if (dt == null)
					return null;
				return PXTimeZoneInfo.ConvertTimeToUtc(dt.Value, LocaleInfo.GetTimeZone());
			}
		}

		/// <exclude/>
		public virtual void PersistCaseCommitments(CR.CRCaseCommitments commitments)
		{
			var cache = Base.Caches<CR.CRCaseCommitments>();
			cache.ResetPersisted(commitments);
			cache.Update(commitments);
			cache.PersistUpdated(commitments);
			cache.Persisted(false);
			cache.Clear();
		}

		/// <exclude/>
		public virtual CaseCommitmentsDto ReadCaseCommitmentsDto(CRCase @case)
		{
			var stats = CRActivityStatistics.PK.Find(Base, @case.NoteID, PKFindOptions.IncludeDirty);
			CaseCommitmentsDto dto = new()
			{
				Case = @case,
				Commitments = CR.CRCaseCommitments.PK.Find(Base, @case.CaseCD, PKFindOptions.IncludeDirty),
				Class = CRCaseClass.PK.Find(Base, @case.CaseClassID, PKFindOptions.IncludeDirty),
				ActivityStatistics = stats,
				SeverityTime = CRClassSeverityTime.PK.Find(Base, @case.CaseClassID, @case.Severity, PKFindOptions.IncludeDirty),
				FirstUnansweredActivity = FirstUnansweredActivity.SelectSingle(@case.NoteID, stats?.LastOutgoingActivityDate),
			};
			FillOriginals(dto);
			return dto;
		}

		/// <exclude/>
		public virtual void FillOriginals(CaseCommitmentsDto dto)
		{

		}

		/// <exclude/>
		public virtual void CalculateInitialResponseTime(CaseCommitmentsDto dto)
		{
			var (@case, commitments, caseClass, stats, tcr, _) = dto;

			if (@case.IsActive is true
				&& tcr is {TrackInitialResponseTime: true}
				&& stats?.InitialOutgoingActivityCompletedAtDate is null)
			{
				commitments.InitialResponseDueDateTime = AddTargetTime(caseClass, @case.ReportedOnDateTime, tcr.InitialResponseTimeTarget);

				CalculateGracePeriodIfNeeded<CR.CRCaseCommitments.initialResponseDueDateTime, CRClassSeverityTime.initialResponseGracePeriod>(dto);
			}
			else if (@case.IsActive is not true
				|| tcr is null or { TrackInitialResponseTime: not true }
				|| stats is { InitialOutgoingActivityCompletedAtDate: not null })
			{
				commitments.InitialResponseDueDateTime = null;
			}
		}

		/// <exclude/>
		public virtual void CalculateResponseTime(CaseCommitmentsDto dto)
		{
			var (@case, commitments, caseClass, stats, tcr, firstUnansweredIncomingActivity) = dto;


			if (@case.IsActive is true
				&& tcr is {TrackResponseTime: true})
			{
				if (stats?.InitialOutgoingActivityCompletedAtDate is null)
				{
					commitments.ResponseDueDateTime = AddTargetTime(caseClass, @case.ReportedOnDateTime, tcr.ResponseTimeTarget);
					CalculateGracePeriodIfNeeded<CR.CRCaseCommitments.responseDueDateTime, CRClassSeverityTime.responseGracePeriod>(dto);
				}
				else if (stats?.LastOutgoingActivityDate is null)
				{
					commitments.ResponseDueDateTime = AddTargetTime(caseClass, @case.ReportedOnDateTime, tcr.ResponseTimeTarget);
				}
				else if (stats?.LastIncomingActivityDate > stats?.LastOutgoingActivityDate || stats?.LastOutgoingActivityDate is null)
				{
					commitments.ResponseDueDateTime = AddTargetTime(caseClass, firstUnansweredIncomingActivity?.CompletedDate ?? stats?.LastIncomingActivityDate, tcr.ResponseTimeTarget);
					CalculateGracePeriodIfNeeded<CR.CRCaseCommitments.responseDueDateTime, CRClassSeverityTime.responseGracePeriod>(dto);
				}
				else if (stats?.LastIncomingActivityDate is null || stats?.LastOutgoingActivityDate > stats?.LastIncomingActivityDate)
				{
					commitments.ResponseDueDateTime = null;
				}
			}
			else if (@case.IsActive is not true
				|| tcr is null or { TrackInitialResponseTime: false, TrackResponseTime: false }
				|| stats?.LastIncomingActivityDate is null
				|| stats?.LastOutgoingActivityDate > stats?.LastIncomingActivityDate)
			{
				commitments.ResponseDueDateTime = null;
			}
		}

		/// <exclude/>
		public virtual void CalculateResolutionTime(CaseCommitmentsDto dto)
		{
			var (@case, commitments, caseClass, _, tcr, _) = dto;

			if (tcr is {TrackResolutionTime: true})
			{
				bool trackByActivity = caseClass.StopTimeCounterType == CRCaseClass.stopTimeCounterType.CaseSolutionProvidedInActivity
					&& @case.SolutionActivityNoteID is null;

				bool trackByCase = caseClass.StopTimeCounterType == CRCaseClass.stopTimeCounterType.CaseDeactivated
					&& @case.IsActive is true;

				if (trackByActivity || trackByCase)
				{
					DateTime? newResolutionDue = AddTargetTime(caseClass, @case.ReportedOnDateTime, tcr.ResolutionTimeTarget);
					if (newResolutionDue is not null)
						commitments.ResolutionDueDateTime = newResolutionDue.Value.AddMilliseconds(- newResolutionDue.Value.Millisecond);
					CalculateGracePeriodIfNeeded<CR.CRCaseCommitments.resolutionDueDateTime, CRClassSeverityTime.resolutionGracePeriod>(dto);
					return;
				}
			}

			bool trackByActivityProvided = caseClass.StopTimeCounterType == CRCaseClass.stopTimeCounterType.CaseSolutionProvidedInActivity
				&& @case.SolutionActivityNoteID is not null;

			bool trackByCaseProvided = caseClass.StopTimeCounterType == CRCaseClass.stopTimeCounterType.CaseDeactivated
				&& @case.IsActive is false;

			if (trackByActivityProvided || trackByCaseProvided)
			{
				commitments.ResolutionDueDateTime = null;
			}
		}

		/// <exclude/>
		public virtual DateTime? AddTargetTime(CRCaseClass caseClass, DateTime? dateTime, int? targetTimeInMinutes)
		{
			if (dateTime == null || targetTimeInMinutes == null)
				return null;

			var calculator = GetWorkTimeCalculator(caseClass);
			var timeSpan = TimeSpan.FromMinutes(targetTimeInMinutes.Value);
			var workTimeSpan = calculator.ToWorkTimeSpan(timeSpan);
			var result = calculator.AddWorkTime(DateTimeInfo.FromLocalTimeZone(dateTime.Value), workTimeSpan);

			return result.DateTime;
		}

		/// <exclude/>
		public virtual IWorkTimeCalculator GetWorkTimeCalculator(CRCaseClass caseClass)
		{
			var key = nameof(IWorkTimeCalculator) + "_" + caseClass.CalendarID;
			var calculator = PXContext.GetSlot<IWorkTimeCalculator>(key);

			if (calculator is not null)
				return calculator;

			return PXContext.SetSlot(key, WorkTimeCalculatorProvider.GetWorkTimeCalculator(caseClass.CalendarID));
		}

		/// <exclude/>
		public virtual void CalculateGracePeriodIfNeeded<TDueDate, TGracePeriod>(CaseCommitmentsDto dto)
			where TDueDate : IBqlField
			where TGracePeriod : IBqlField
		{
			var (@case, commitments, caseClass, _, tcr, _) = dto;
			if (dto.OriginalCase is null || dto.OriginalCommitments is null)
				return;


			if (@case.Severity == dto.OriginalCase.Severity && @case.CaseClassID == dto.OriginalCase.CaseClassID)
				return;

			var cache = Base.Caches<CR.CRCaseCommitments>();
			var oldDue = cache.GetValue<TDueDate>(dto.OriginalCommitments) as DateTime?;

			var now = PXTimeZoneInfo.Now;
			if (oldDue <= now)
				return;

			var newDue = cache.GetValue<TDueDate>(commitments) as DateTime?;
			var severityCache = Base.Caches[typeof(CRClassSeverityTime)];
			var gracePeriod = severityCache.GetValue<TGracePeriod>(tcr) as int?;
			var graceTime = AddTargetTime(caseClass, now, gracePeriod);
			if (newDue >= graceTime)
				return;

			cache.SetValue<TDueDate>(commitments, graceTime);
		}

		public virtual void EnsureCaseCommitmentsExists(CRCase @case)
		{
			if (@case is null)
				return;

			if (Base.Caches<CRCase>().GetStatus(@case).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted) // don't insert for deleted cases
				&& CaseCommitments?.SelectSingle() is null)
			{
				CaseCommitments?.Insert(new());
			}
		}

		#endregion
	}
}
