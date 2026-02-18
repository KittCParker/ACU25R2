using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.PO;
using System.Collections;
using System.Linq;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM.Project.Overview
{
	/// <summary>
	/// The 'Cost Projections' section on the PM301500 screen.
	/// </summary>
	public class CostProjectionByDateExt: ProjectOverviewExtension
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.construction>();
		}

		[PXViewName(PM.Messages.CostProjectionByDate)]
		public SelectFrom<PMCostProjectionByDate>.View ActualCostProjection;

		public virtual IEnumerable actualCostProjection()
		{
			yield return Base.GetActualCostProjectionByDate();
		}

		[PXViewName(PM.Messages.CostProjectionDetail)]
		public SelectFrom<PMCostProjectionByDateLine>
			.Where<PMCostProjectionByDateLine.refNbr.IsEqual<PMCostProjectionByDate.refNbr.FromCurrent>>
			.OrderBy<PMCostProjectionByDateLine.lineNbr.Asc>.View ActualCostProjectionItems;

		public virtual IEnumerable actualCostProjectionItems()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = false
			};

			if (ActualCostProjection.Current == null)
				return result;

			var items = SelectFrom<PMCostProjectionByDateLine>
				.Where<PMCostProjectionByDateLine.refNbr.IsEqual<PMCostProjectionByDate.refNbr.FromCurrent>>
				.OrderBy<PMCostProjectionByDateLine.lineNbr.Asc>.View.Select(Base).RowCast<PMCostProjectionByDateLine>().ToArray();

			if (items.Length > 1)
			{
				var totals = ActualCostProjection.Current;

				var header = new PMCostProjectionByDateLine
				{
					RefNbr = totals.RefNbr,
					LineNbr = 0,
					ProjectID = totals.ProjectID,
					CompletedPct = totals.CompletedPctTotal,
					CuryAmountToComplete = totals.CuryAmountToCompleteTotal,
					AmountToComplete = totals.AmountToCompleteTotal,
					CuryProjectedAmount = totals.CuryProjectedAmountTotal,
					ProjectedAmount = totals.ProjectedAmountTotal,
					CuryBudgetedAmount = totals.CuryBudgetedAmountTotal,
					BudgetedAmount = totals.BudgetedAmountTotal,
					CuryOriginalBudgetedAmount = totals.CuryOriginalBudgetedAmountTotal,
					OriginalBudgetedAmount = totals.OriginalBudgetedAmountTotal,
					CuryRevisedBudgetedAmount = totals.CuryRevisedBudgetedAmountTotal,
					RevisedBudgetedAmount = totals.RevisedBudgetedAmountTotal,
					CuryChangeOrderAmount = totals.CuryChangeOrderAmountTotal,
					ChangeOrderAmount = totals.ChangeOrderAmountTotal,
					CuryPendingChangeOrderAmount = totals.CuryPendingChangeOrderAmountTotal,
					PendingChangeOrderAmount = totals.PendingChangeOrderAmountTotal,
					CuryActualAmount = totals.CuryActualAmountTotal,
					ActualAmount = totals.ActualAmountTotal,
					CuryCommitmentOpenAmount = totals.CuryCommitmentOpenAmountTotal,
					CommitmentOpenAmount = totals.CommitmentOpenAmountTotal,
					CuryPendingCommitmentAmount = totals.CuryPendingCommitmentAmountTotal,
					PendingCommitmentAmount = totals.PendingCommitmentAmountTotal
				};

				result.Add(header);
			}

			result.AddRange(items);

			return result;
		}

		protected virtual void _(Events.RowSelected<PMCostProjectionByDate> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMCostProjectionByDateLine> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		#region Actions

		public PXAction<PMCostProjectionByDate> viewCostProjectionCostCommitments;
		[PXUIField(DisplayName = PM.Messages.ViewCommitments, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewCostProjectionCostCommitments(PXAdapter adapter)
		{
			CommitmentInquiry graph = PXGraph.CreateInstance<CommitmentInquiry>();
			graph.Filter.Current.ProjectID = ActualCostProjection.Current.ProjectID;
			graph.Filter.Current.ProjectTaskID = ActualCostProjectionItems.Current?.TaskID;
			graph.Filter.Current.AccountGroupID = ActualCostProjectionItems.Current?.AccountGroupID;
			graph.Filter.Current.InventoryID = ActualCostProjectionItems.Current?.InventoryID;
			graph.Filter.Current.CostCode = ActualCostProjectionItems.Current?.CostCodeID;

			ProjectAccountingService.NavigateToView(
				graph,
				nameof(graph.Items),
				PM.Messages.ViewCommitments,
				DataViewFilter.Create($"{nameof(POOrder)}__{nameof(POOrder.OrderDate)}", PXCondition.LE, ActualCostProjection.Current.ProjectionDate)
			);

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> viewCostProjectionCostTransactions;
		[PXUIField(DisplayName = PM.Messages.ViewTransactions, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable ViewCostProjectionCostTransactions(PXAdapter adapter)
		{
			TransactionInquiry graph = PXGraph.CreateInstance<TransactionInquiry>();
			graph.Filter.Current.ProjectID = ActualCostProjection.Current.ProjectID;
			graph.Filter.Current.ProjectTaskID = ActualCostProjectionItems.Current?.TaskID;
			graph.Filter.Current.AccountGroupID = ActualCostProjectionItems.Current?.AccountGroupID;
			graph.Filter.Current.AccountGroupType = graph.Filter.Current.AccountGroupID == null ? GL.AccountType.Expense : null;
			graph.Filter.Current.InventoryID = ActualCostProjectionItems.Current?.InventoryID;
			graph.Filter.Current.CostCode = ActualCostProjectionItems.Current?.CostCodeID;
			graph.Filter.Current.IncludeUnreleased = false;

			ProjectAccountingService.NavigateToView(
				graph,
				nameof(graph.Transactions),
				PM.Messages.ViewTransactions,
				DataViewFilter.Create(nameof(PMTran.Date), PXCondition.LE, ActualCostProjection.Current.ProjectionDate)
			);

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> runProjectCostAnalysis;
		[PXUIField(DisplayName = "View Finance Chart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable RunProjectCostAnalysis(PXAdapter adapter)
		{
			ProjectDateSensitiveCostsInquiry graph = PXGraph.CreateInstance<ProjectDateSensitiveCostsInquiry>();
			var revision = graph.Revision.Current;
			revision.ProjectID = ActualCostProjection.Current.ProjectID;
			revision.ProjectTaskID = ActualCostProjectionItems.Current?.TaskID;
			revision.AccountGroupID = ActualCostProjectionItems.Current?.AccountGroupID;
			revision.AccountGroups = GL.AccountType.Expense;
			revision.InventoryID = ActualCostProjectionItems.Current?.InventoryID;
			revision.CostCodeID = ActualCostProjectionItems.Current?.CostCodeID;
			revision.EndDate = ActualCostProjection.Current.ProjectionDate;
			revision.GroupByAccountGroupID = ActualCostProjection.Current.GroupByAccountGroupID;
			revision.GroupByProjectTaskID = ActualCostProjection.Current.GroupByProjectTaskID;
			revision.GroupByInventoryID = ActualCostProjection.Current.GroupByInventoryID;
			revision.GroupByCostCodeID = ActualCostProjection.Current.GroupByCostCodeID;

			graph.Revision.Insert(revision);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}
		#endregion
	}
}
