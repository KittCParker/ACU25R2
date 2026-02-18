using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CR.Extensions.CRCaseCommitments;
using System;
using System.Collections;
using PX.Common;
using PX.Data.BQL;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Workflows;
using PX.Objects.EP;
using PX.Objects.CS;
using PX.Objects.CS.Services.WorkTimeCalculation;
using System.Linq;

namespace PX.Objects.CR.CRCaseMaint_Extensions
{
	public class CRCaseClassMaint_CommitmentsExt : PXGraphExtension<CRCaseClassMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.caseCommitmentsTracking>();

		#region Selects

		[PXViewName(Messages.CaseClassReaction)]
		public SelectFrom<CRClassSeverityTime>
			.Where<CRClassSeverityTime.caseClassID.IsEqual<CRCaseClass.caseClassID.FromCurrent>>
			.View
			CaseClassesReaction;

		protected virtual bool NeedTrackingSolutionsInActivities => CaseClassesReaction.SelectMain().Any(c => c.TrackResolutionTime is true);

		#endregion

		#region Events

		protected virtual void _(Events.RowPersisting<CRCaseClass> e)
		{
			var row = e.Row as CRCaseClass;

			if (row == null || e.Operation == PXDBOperation.Delete)
				return;

			if (Base.IsImport
				&& row.TrackSolutionsInActivities is false
				&& NeedTrackingSolutionsInActivities)
			{
				row.TrackSolutionsInActivities = true;
			}
		}

		protected virtual void _(Events.FieldUpdated<CRClassSeverityTime, CRClassSeverityTime.trackResolutionTime> e)
		{
			if (e.Row == null)
				return;

			if (NeedTrackingSolutionsInActivities && Base.CaseClasses.Current is { } current)
			{
				current.TrackSolutionsInActivities = true;

				Base.CaseClasses.Update(current);
			}
		}

		protected virtual void _(Events.FieldUpdated<CRCaseClass, CRCaseClass.calendarID> e)
		{
			if (e.Row == null
			 || e.NewValue is not string newCalendarId
			 || e.OldValue is not string oldCalendarId
			 || newCalendarId == oldCalendarId)
				return;

			var oldCalculator = WorkTimeCalculatorProvider.GetWorkTimeCalculator(oldCalendarId);
			var newCalculator = WorkTimeCalculatorProvider.GetWorkTimeCalculator(newCalendarId);

			foreach (var commitments in CaseClassesReaction.SelectMain())
			{
				Recalculate<CRClassSeverityTime.resolutionGracePeriod>();
				Recalculate<CRClassSeverityTime.resolutionTimeTarget>();
				Recalculate<CRClassSeverityTime.responseGracePeriod>();
				Recalculate<CRClassSeverityTime.responseTimeTarget>();
				Recalculate<CRClassSeverityTime.initialResponseGracePeriod>();
				Recalculate<CRClassSeverityTime.initialResponseTimeTarget>();

				CaseClassesReaction.Update(commitments);

				void Recalculate<TField>() where TField : IBqlField
				{
					if (CaseClassesReaction.Cache.GetValue<TField>(commitments) is not int oldValue)
						return;

					var oldTimeSpan = TimeSpan.FromMinutes(oldValue);
					var oldWorkTime = oldCalculator.ToWorkTimeSpan(oldTimeSpan);
					var newWorkTimeInfo = WorkTimeInfo.FromWorkTimeSpan(oldWorkTime);
					var newWorkTime = newCalculator.ToWorkTimeSpan(newWorkTimeInfo);

					CaseClassesReaction.Cache.SetValue<TField>(commitments, (int)newWorkTime.TotalMinutes);
				}
			}
		}

		protected virtual void _(Events.RowSelected<CRCaseClass> e)
		{
			if (e.Row == null)
				return;

			var row = e.Row as CRCaseClass;

			if (row.StopTimeCounterType is CRCaseClass.stopTimeCounterType.CaseSolutionProvidedInActivity && row.TrackSolutionsInActivities is false)
			{
				if (NeedTrackingSolutionsInActivities)
				{
					e.Cache.RaiseExceptionHandling<CRCaseClass.trackSolutionsInActivities>(
						row, row.StopTimeCounterType,
						new PXSetPropertyException<CRCaseClass.trackSolutionsInActivities>(MessagesNoPrefix.ConsiderTurnOnTrackSolutionsInActivities, PXErrorLevel.Warning));
				}
			}
			else
				e.Cache.RaiseExceptionHandling<CRCaseClass.trackSolutionsInActivities>(row, row.StopTimeCounterType, null);
		}

		#endregion
	}
}
