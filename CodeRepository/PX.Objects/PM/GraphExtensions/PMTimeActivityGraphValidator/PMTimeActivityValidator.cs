using PX.Data;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;

namespace PX.Objects.PM
{
	public abstract class PMTimeActivityValidator<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		protected virtual void _(Events.FieldVerifying<PMTimeActivity.projectTaskID> e)
		{
			PMTimeActivity activity = e.Row as PMTimeActivity;
			if (e.Row == null)
				return;

			if (e.NewValue != null && e.NewValue is int)
			{
				PMTask task = PXSelect<PMTask>.Search<PMTask.projectID, PMTask.taskID>(e.Cache.Graph, activity.ProjectID, e.NewValue);

				if (task?.IsCancelled == true)
				{
					throw new PXSetPropertyException<PMTimeActivity.projectTaskID>(Messages.ProjectTaskIsCanceled)
					{
						ErrorValue = task.TaskCD
					};
				}

				if (task?.IsCompleted == true)
				{
					throw new PXSetPropertyException<PMTimeActivity.projectTaskID>(Messages.ProjectTaskIsCompleted)
					{
						ErrorValue = task.TaskCD
					};
				}
			}
		}

		protected virtual void _(Events.RowPersisting<PMTimeActivity> e)
		{
			if (e.Row == null)
				return;

			PMTimeActivity activity = e.Row;

			if (activity.ProjectID != null && activity.ProjectTaskID != null)
			{
				e.Cache.VerifyFieldAndRaiseException<PMTimeActivity.projectTaskID>(e.Row);
			}
		}
	}
}
