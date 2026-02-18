using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class ProjectTaskEntryClockIn : ClockInClockOutBase<ProjectTaskEntry, PMTask>
	{
		public new static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();

		public override TimeLogData GetTimeLogData(Guid? noteID)
		{
			const int maxFieldLength = 255;
			TimeLogData data = base.GetTimeLogData(noteID);

			PMTask task = PXSelect<PMTask, Where<PMTask.noteID, Equal<Required<PMTask.noteID>>>>.SelectSingleBound(Base, null, noteID);
			if (task != null)
			{
				data.ProjectID = task.ProjectID;
				data.TaskID = task.TaskID;
				data.Summary = task.Description;

				PMProject project = PXSelectorAttribute.Select<PMTask.projectID>(Base.Task.Cache, task) as PMProject;
				string documentNbr = project != null
					? $"{project.ContractCD.TrimEnd()}, {task.TaskCD.TrimEnd()}"
					: task.TaskCD;
				data.DocumentNbr = documentNbr.Substring(0, Math.Min(maxFieldLength, documentNbr.Length));
			}

			return data;
		}

		public override Guid? SelectEntityID(Dictionary<string, string> fields)
		{
			if (fields.TryGetValue(nameof(PMTask.ProjectID), out string projectCD) &&
				fields.TryGetValue(nameof(PMTask.TaskCD), out string taskCD))
			{
				projectCD = PrepareKeyCD(projectCD);
				taskCD = PrepareKeyCD(taskCD);

				PMTask task = PXSelectJoin<PMTask,
					InnerJoin<PMProject, On<PMProject.contractID, Equal<PMTask.projectID>>>,
					Where<PMProject.contractCD, Equal<Required<PMProject.contractCD>>,
					And<PMTask.taskCD, Equal<Required<PMTask.taskCD>>>>>.SelectSingleBound(Base, null, projectCD, taskCD);

				return task?.NoteID;
			}

			return null;
		}

		private string PrepareKeyCD(string value) => value.Replace('+', ' ').TrimEnd();

		public override Type DbTable => typeof(PMTask);
		public override string NoteIdField => typeof(PMTask.noteID).Name;
	}
}
