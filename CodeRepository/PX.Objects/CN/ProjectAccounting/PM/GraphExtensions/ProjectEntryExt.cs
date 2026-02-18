using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.ProjectAccounting.Descriptor;
using PX.Objects.CN.ProjectAccounting.PM.Services;
using PX.Objects.CS;
using PX.Objects.PM;


namespace PX.Objects.CN.ProjectAccounting.PM.GraphExtensions
{
	public class ProjectEntryBaseExt<TProjectGraph> : ProjectEntrySharedComponent<TProjectGraph>
		where TProjectGraph : ProjectEntryBase<TProjectGraph>
	{
		public PXAction<PMProject> aia;
		[PXUIField(DisplayName = "AIA Report")]
		[PXButton(DisplayOnMainToolbar = false, VisibleOnProcessingResults = false)]
		protected virtual IEnumerable Aia(PXAdapter adapter)
		{
			if (Base.Invoices.Current != null && !string.IsNullOrEmpty(Base.Invoices.Current.ProformaRefNbr))
			{
				ProformaEntry entry = PXGraph.CreateInstance<ProformaEntry>();
				ProformaEntryExt ext = entry.GetExtension<ProformaEntryExt>();
				entry.Document.Current = PXSelect<PMProforma, Where<PMProforma.refNbr,
					Equal<Current<PMBillingRecord.proformaRefNbr>>,
					And<PMProforma.corrected, NotEqual<True>>>>.Select(Base);
				ext.aia.Press();
			}

			return adapter.Get();
		}

		protected virtual void _(Events.RowPersisting<PMProject> e)
		{
			Dictionary<int, PMTask> tasks = Base.Tasks.Select().RowCast<PMTask>().ToDictionary(task => task.TaskID.Value);

			foreach (PMCostBudget budget in Base.CostBudget.Cache.Inserted)
			{
				PMTask task;
				if (budget.ProjectTaskID != null && tasks.TryGetValue(budget.ProjectTaskID.Value, out task) && task.Type == ProjectTaskType.Revenue)
				{
					Base.CostBudget.Cache.RaiseException<PMCostBudget.projectTaskID>(budget, ProjectAccountingMessages.CostTaskTypeIsNotValid, task.TaskCD);
				}
			}

			foreach (PMCostBudget budget in Base.CostBudget.Cache.Updated)
			{
				PMTask task;
				if (budget.ProjectTaskID != null && tasks.TryGetValue(budget.ProjectTaskID.Value, out task) && task.Type == ProjectTaskType.Revenue)
				{
					Base.CostBudget.Cache.RaiseException<PMCostBudget.projectTaskID>(budget, ProjectAccountingMessages.CostTaskTypeIsNotValid, task.TaskCD);
				}
			}

			foreach (PMRevenueBudget budget in Base.RevenueBudget.Cache.Inserted)
			{
				PMTask task;
				if (budget.ProjectTaskID != null && tasks.TryGetValue(budget.ProjectTaskID.Value, out task) && task.Type == ProjectTaskType.Cost)
				{
					Base.RevenueBudget.Cache.RaiseException<PMRevenueBudget.projectTaskID>(budget, ProjectAccountingMessages.RevenueTaskTypeIsNotValid, task.TaskCD);
				}
			}

			foreach (PMRevenueBudget budget in Base.RevenueBudget.Cache.Updated)
			{
				PMTask task;
				if (budget.ProjectTaskID != null && tasks.TryGetValue(budget.ProjectTaskID.Value, out task) && task.Type == ProjectTaskType.Cost)
				{
					Base.RevenueBudget.Cache.RaiseException<PMRevenueBudget.projectTaskID>(budget, ProjectAccountingMessages.RevenueTaskTypeIsNotValid, task.TaskCD);
				}
			}
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			if (e.Row == null) return;

			costProjection.SetEnabled(e.Row.Status != ProjectStatus.Closed);
		}

		public PXAction<PMProject> costProjection;
		[PXUIField(DisplayName = Objects.PM.Messages.CostProjection, MapEnableRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual IEnumerable CostProjection(PXAdapter adapter)
		{
			if (Base.Project.Current != null)
			{
				ProjectCostProjectionByDateEntry graph = PXGraph.CreateInstance<ProjectCostProjectionByDateEntry>();
				PMCostProjectionByDate exists = SelectFrom<PMCostProjectionByDate>
					.Where<PMCostProjectionByDate.projectID.IsEqual<Data.BQL.@P.AsInt>>
					.OrderBy<Desc<PMCostProjectionByDate.date>>.View.Select(Base);
				if (exists != null)
				{
					graph.Document.Current = exists;
				}
				else
				{
					graph.Document.Insert();
					graph.Document.Current.ProjectID = Base.Project.Current.ContractID;
					graph.Document.Cache.IsDirty = false;
				}

				throw new PXRedirectRequiredException(graph, "CostProjection");
			}
			return adapter.Get();
		}

		protected virtual void _(Events.RowPersisting<PMTask> args)
		{
			var projectTask = args.Row;
			if (projectTask != null)
			{
				var projectTaskTypeUsageService = new ProjectTaskTypeUsageInConstructionValidationService();
				projectTaskTypeUsageService.ValidateProjectTaskType(args.Cache, projectTask);
			}
		}

		protected virtual void _(Events.RowSelected<PMBillingRecord> e)
		{
			if (e.Row != null && !string.IsNullOrEmpty(e.Row.ProformaRefNbr) && IsAIAOutdated(e.Row.ProjectID, e.Row.ProformaRefNbr))
			{
				PXUIFieldAttribute.SetWarning(e.Cache, e.Row, nameof(PMBillingRecord.ProformaRefNbr), PX.Objects.PM.Messages.AIAIsOutdated);
			}
		}

		protected int? outdatedForProject;
		protected HashSet<string> outdatedAIA;
		protected virtual bool IsAIAOutdated(int? projectID, string proformaRefNbr)
		{
			if (outdatedForProject != null && outdatedForProject != projectID)
			{
				outdatedForProject = null;
				outdatedAIA = null;
			}

			if (outdatedAIA == null)
			{
				var select = new PXSelect<PMProforma,
					Where<PMProforma.projectID, Equal<Required<PMProject.contractID>>,
					And<PMProforma.isAIAOutdated, Equal<True>>>>(Base);

				outdatedForProject = projectID;
				outdatedAIA = new HashSet<string>();
				foreach (PMProforma proforma in select.Select(projectID))
				{
					outdatedAIA.Add(proforma.RefNbr);
				}
			}

			return outdatedAIA.Contains(proformaRefNbr);
		}

		protected virtual void _(Events.RowInserted<PMCostBudget> e)
		{
			if (Base.IsCopyPaste)
			{
				e.Cache.SetValue<PMCostBudget.costProjectionCompletedPct>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.costProjectionCostAtCompletion>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.costProjectionCostToComplete>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.costProjectionQtyAtCompletion>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.costProjectionQtyToComplete>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.curyCostProjectionCostAtCompletion>(e.Row, 0m);
				e.Cache.SetValue<PMCostBudget.curyCostProjectionCostToComplete>(e.Row, 0m);
			}
		}
	}

	public class ProjectEntryExt : ProjectEntryBaseExt<ProjectEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.construction>();
	}

	public class ProjectOverviewExt : ProjectEntryBaseExt<ProjectOverview>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.construction>();
	}

	public class ProjectEntryExt_Workflow : PXGraphExtension<ProjectEntry_Workflow, ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectEntry, PMProject>());

		protected static void Configure(WorkflowContext<ProjectEntry, PMProject> context)
		{
			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						actions.Add<ProjectEntryExt>(g => g.costProjection,
							c => c.WithCategory(context.Categories.Get(ToolbarCategory.ActionCategoryNames.BudgetOperations)));
					});
			});
		}
	}
}
