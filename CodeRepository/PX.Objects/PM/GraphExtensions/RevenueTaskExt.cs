using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public abstract class RevenueTaskExt<T, D>: PXGraphExtension<T>
		where T: PXGraph
		where D: PMBudget, IBqlTable, new()
	{
		public bool SuppressRevenueTaskIDDefaulting { get; set; }

		protected virtual void _(Events.FieldDefaulting<D, PMBudget.revenueTaskID> e)
		{
			if (SuppressRevenueTaskIDDefaulting)
				return;

			PMProject project = GetProject();

			if (project == null) return;

			object budgetType = e.Cache.GetValue<PMBudget.type>(e.Row);

			if ( (string) budgetType == GL.AccountType.Income) return;

			if (Base.IsImportFromExcel || Base.IsImport)
			{
				object pendingValue = e.Cache.GetValuePending<PMBudget.revenueTaskID>(e.Row);
				if (pendingValue != PXCache.NotSetValue)
				{
					PMTask task = PMTask.UK.Find(Base, project.ContractID, (string) pendingValue, PKFindOptions.IncludeDirty);
					if (task != null && task.Type != ProjectTaskType.Cost)
					{
						e.NewValue = task.TaskID;
						return;
					}
				}
			}
						
			if (e.Row != null && project != null && e.Row.TaskID != null)
			{
				PMTask task = PMTask.PK.Find(Base, project.ContractID, e.Row.TaskID, PKFindOptions.IncludeDirty);
				if (task != null && task.Type == ProjectTaskType.CostRevenue)
				{
					e.NewValue = task.TaskID;
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<D, PMBudget.projectTaskID> e)
		{
			e.Cache.SetDefaultExt(e.Row, nameof(PMBudget.RevenueTaskID));
		}

		protected virtual void _(Events.FieldUpdated<PMTask, PMTask.type> e)
		{
			if (e.Row.Type == ProjectTaskType.Cost)
			{
				ClearRevenueTask(e.Row.TaskID);
			}
		}

		protected virtual void _(Events.RowDeleted<PMTask> e)
		{
			ClearRevenueTask(e.Row.TaskID);
		}

		protected virtual void ClearRevenueTask(int? taskID)
		{
			var select = new PXSelect<D,
					Where<PMBudget.revenueTaskID, Equal<Required<PMBudget.revenueTaskID>>>>(Base);

			foreach (D item in select.Select(taskID))
			{
				Base.Caches[typeof(D)].SetValue<PMBudget.revenueTaskID>(item, null);
				Base.Caches[typeof(D)].MarkUpdated(item);
			}
		}

		protected abstract PMProject GetProject();
	}

	public class ProjectEntryRevenueTaskExt: RevenueTaskExt<ProjectEntry, PMCostBudget>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected override PMProject GetProject()
		{
			return Base.Project.Current;
		}
	}

	public class TemplateMaintRevenueTaskExt: RevenueTaskExt<TemplateMaint, PMCostBudget>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected override PMProject GetProject()
		{
			return Base.Project.Current;
		}
	}

	public class ProjectBalanceMaintRevenueTaskExt: RevenueTaskExt<ProjectBalanceMaint, PMBudget>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected override PMProject GetProject()
		{
			return Base.project.Current;
		}
	}

	public class ProjectTaskEntryRevenueTaskExt : RevenueTaskExt<ProjectTaskEntry, PMBudget>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected override PMProject GetProject()
		{
			return Base.Project.Current;
		}
	}

}
