using PX.Data;
using PX.Common;
using PX.Data.BQL.Fluent;
using PX.Objects.EP;
using System;

namespace PX.Objects.CR.Extensions.CRCaseCommitments
{
	/// <exclude/>
	public abstract class CRCaseCommitmentsExt_OfCase<TGraph> : CRCaseCommitmentsExt<TGraph>
		where TGraph : PXGraph
	{
		#region Selects

		[PXHidden]
		public SelectFrom<
				CRClassSeverityTime>
			.Where<
				CRClassSeverityTime.caseClassID.IsEqual<CRCase.caseClassID.FromCurrent>
				.And<CRClassSeverityTime.severity.IsEqual<CRCase.severity.FromCurrent>>>
			.View
			TargetConfigRecord;

		#endregion

		#region ctor

		private const string OriginalCaseFieldStatesSlotName = nameof(CRCase) + nameof(OriginalCaseFieldStatesSlotName);

		/// <exclude/>
		protected bool CommitmentsChanged { get; set; }
		public bool SuspendCalculation { get; set; }

		#endregion

		#region Methods

		/// <exclude/>
		protected virtual string GetCaseFieldSlotName(CRCase @case) => OriginalCaseFieldStatesSlotName + "_" + @case?.CaseCD;

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public virtual bool PrePersist(
			Func<bool> base_PrePersist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (base_PrePersist())
			{
				EnsureCaseCommitmentsExists(Base.Caches<CRCase>().Rows.Current);
				return true;
			}
			return false;
		}

		/// Overrides <seealso cref="PXGraph.PreCommit"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void PreCommit()
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (CommitmentsChanged)
				PersistCommitmentsForRelatedActivities(ReadCaseCommitmentsDto(Base.Caches<CRCase>().Rows.Current));
		}

		/// <exclude/>
		public override void FillOriginals(CaseCommitmentsDto dto)
		{
			var cache = Base.Caches<CRCase>();
			if (cache.GetStatus(dto.Case).IsIn(PXEntryStatus.Modified, PXEntryStatus.Updated))
			{
				dto.OriginalCase        = cache.GetOriginal(dto.Case);
				dto.OriginalCommitments = Base.Caches<CR.CRCaseCommitments>().GetOriginal(dto.Commitments);
			}
		}


		/// <exclude/>
		public virtual void SetStateForOriginalFields(CRCase @case, CR.CRCaseCommitments commitments)
		{
			// optimization because original goest to db in WF when changing currents
			var slot = PXContext.EnsureSlot(GetCaseFieldSlotName(@case), () =>
			{
				CRCase originalCurrent =
					Base.Caches<CRCase>().GetStatus(@case) == PXEntryStatus.Inserted
					? null
					: Base.Caches<CRCase>().GetOriginal(@case);

				var originalTcr = @case == null
					? null
					: TargetConfigRecord.View.SelectSingleBound(new[] { originalCurrent }) as CRClassSeverityTime;

				var originalClass = @case == null
					? null
					: CRCase.FK.Class.FindParent(Base, originalCurrent);

				return new
				{
					originalTcr?.TrackInitialResponseTime,
					originalTcr?.TrackResponseTime,
					originalTcr?.TrackResolutionTime,
					originalClass?.TrackSolutionsInActivities,
				};
			});


			Base.Caches<CRCase>()
				.AdjustUI(@case)
				.For<CRCase.solutionActivityNoteID>(ui => ui.Visible = ui.Enabled = slot.TrackSolutionsInActivities is true)
				.For<CRCase.solutionProvidedDateTime>(ui => ui.Visible = slot.TrackResolutionTime is true);

			CaseCommitments.Cache
				.AdjustUI(commitments)
				.For<CR.CRCaseCommitments.initialResponseDueDateTime>(ui => ui.Visible = slot.TrackInitialResponseTime is true)
				.For<CR.CRCaseCommitments.headerInitialResponseDueDateTime>(ui =>
				{
					ui.Visible = slot.TrackInitialResponseTime is true
						&& commitments is {
							InitialResponseDueDateTime: { } initialResponse,
							ResponseDueDateTime       : var response
						}
						&& (response is null || initialResponse <= response);
				})
				.For<CR.CRCaseCommitments.responseDueDateTime>(ui => ui.Visible = slot.TrackResponseTime is true)
				.For<CR.CRCaseCommitments.headerResponseDueDateTime>(ui =>
				{
					ui.Visible = slot.TrackResponseTime is true
						&& commitments is {
							InitialResponseDueDateTime: var initialResponse,
							ResponseDueDateTime       : { } response
						}
						&& (initialResponse is null || response < initialResponse);
				})
				.For<CR.CRCaseCommitments.resolutionDueDateTime>(ui => ui.Visible = slot.TrackResolutionTime is true)
				.For<CR.CRCaseCommitments.headerResolutionDueDateTime>(ui =>
				{
					ui.Visible = slot.TrackResolutionTime is true
						&& @case is {IsActive: true};
				});

		}

		/// Overrides <seealso cref="PXGraph.PostPersist"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void PostPersist()
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			// hack to properly fill state of ref fields of case to show header fields
			// because after refresh header fields states collected before row selected
			PXContext.ClearSlot(GetCaseFieldSlotName(Base.Caches<CRCase>().Rows.Current));
			SetStateForOriginalFields(Base.Caches<CRCase>().Rows.Current, CaseCommitments.SelectSingle());
		}

		#endregion

		#region Events

		[PXDefault]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRCase.reportedOnDateTime> e) { }

		[PXFormula(typeof(Concat<TypeArrayOf<IBqlOperand>.FilledWith<Selector<CRActivity.type, EPActivityType.description>, Space, PX.Data.RTrim<CRActivity.startDate>, Space, CRActivity.subject>>))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRActivity.selectorDescription> e) { }

		protected virtual void _(Events.RowSelected<CRCase> e)
		{
			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected
			SetStateForOriginalFields(e.Row, CaseCommitments.View.SelectSingleBound(new object[]{e.Row }) as CR.CRCaseCommitments);
		}

		protected virtual void _(Events.RowSelected<CR.CRCaseCommitments> e)
		{
			SetStateForOriginalFields(Base.Caches<CRCase>().Rows.Current, e.Row);
		}

		protected virtual void _(Events.RowPersisting<CRCase> e, PXRowPersisting del)
		{
			del?.Invoke(e.Cache, e.Args);

			if (e.Row == null || e.Operation == PXDBOperation.Delete || SuspendCalculation)
				return;

			CommitmentsChanged = CalculateCaseCommitments(ReadCaseCommitmentsDto(e.Row));
		}

		#endregion
	}
}
