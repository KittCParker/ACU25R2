using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;
using System.Collections;

namespace PX.Objects.PM
{
	public abstract class PMTaskValidator<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public virtual void VerifyCostCodeActive(PMTask task)
		{
			if (task == null)
			{
				return;
			}

			PMBudget budget = SelectFrom<PMBudget>
				.InnerJoin<PMCostCode>.On<PMBudget.costCodeID.IsEqual<PMCostCode.costCodeID>>
				.Where<PMBudget.projectID.IsEqual<P.AsInt>
					.And<PMBudget.projectTaskID.IsEqual<P.AsInt>>
					.And<PMCostCode.isActive.IsNotEqual<True>>>
				.View
				.SelectSingleBound(Base, null, task.ProjectID, task.TaskID);

			if (budget != null)
			{
				var ex = GetCostCodeValidationException(task);
				if (ex != null)
				{
					throw ex;
				}
			}
		}

		public abstract Exception GetCostCodeValidationException(PMTask task);
	}

	public class PMTaskEntryValidator : PMTaskValidator<ProjectTaskEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.costCodes>();
		}

		/// Overrides <seealso cref="ProjectTaskEntry.Activate(PXAdapter)"/>
		[PXOverride]
		public IEnumerable Activate(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_Activate)
		{
			var task = Base.Task.Current;
			if (task != null)
			{
				VerifyCostCodeActive(task);
			}
			return base_Activate(adapter);
		}

		public override Exception GetCostCodeValidationException(PMTask task)
		{
			var project = (PMProject)Base.Project.Select();

			return new PXException(Messages.CannotActivateProjectTaskWithInactiveCostCode,
				task.TaskCD,
				project?.ContractCD ?? string.Empty);
		}
	}

	public class PMProjectEntryTaskValidator : PMTaskValidator<ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.costCodes>();
		}

		protected virtual void _(Events.FieldVerifying<PMTask, PMTask.status> e)
		{
			if (e.Row != null && (string)e.NewValue == ProjectTaskStatus.Active)
			{
				VerifyCostCodeActive(e.Row);
			}
		}

		public override Exception GetCostCodeValidationException(PMTask task)
		{
			return new PXSetPropertyException(Messages.CannotActivateTaskWithInactiveCostCode, task.TaskCD);
		}
	}
}
