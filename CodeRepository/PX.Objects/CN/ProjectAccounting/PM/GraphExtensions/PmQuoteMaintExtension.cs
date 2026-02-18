using System;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Objects.CN.ProjectAccounting.PM.Services;
using PX.Objects.CS;
using PX.Objects.PM;


namespace PX.Objects.CN.ProjectAccounting.PM.GraphExtensions
{
	public class PmQuoteMaintExtension : PXGraphExtension<PMQuoteMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.construction>();

		[InjectDependency]
		public IProjectTaskDataProvider ProjectTaskDataProvider { get; set; }

		/// Overrides <seealso cref="PMQuoteMaint.AddingTasksToProject(PMQuote, ProjectEntry, Dictionary{string, int}, Dictionary{int, int}, bool?, bool?)"/>
		[PXOverride]
		public void AddingTasksToProject(
			PMQuote quote,
			ProjectEntry projectEntry,
			Dictionary<string, int> taskMap,
			Dictionary<int, int> templateToNewTaskMap,
			bool? copyNotes,
			bool? copyFiles,
			Action<PMQuote, ProjectEntry, Dictionary<string, int>, Dictionary<int, int>, bool?, bool?> base_AddingTasksToProject)
		{
			base_AddingTasksToProject(quote, projectEntry, taskMap, templateToNewTaskMap, copyNotes, copyFiles);
			var quoteTasks = Base.Tasks.Select().FirstTableItems;
			var projectTasks = projectEntry.Tasks.Select().FirstTableItems;
			projectTasks.ForEach(t => CopyTaskType(t, quoteTasks));
		}

		/// Overrides <seealso cref="PMQuoteMaint.RedefaultTasksFromTemplate(PMQuote)"/>
		[PXOverride]
		public void RedefaultTasksFromTemplate(PMQuote quote,
			Action<PMQuote> base_RedefaultTasksFromTemplate)
		{
			Base.DeleteAllTasks();

			var tasks = ProjectTaskDataProvider.GetProjectTasks(Base, quote.TemplateID);

			foreach (var task in tasks.Where(t => t.AutoIncludeInPrj == true))
			{
				Base.InsertNewTaskWithProjectTask(quote, task, (qt, pt) => { qt.Type = pt.Type; });
			}
		}

		private static void CopyTaskType(PMTask task, IEnumerable<PMQuoteTask> quoteTasks)
		{
			var relatedQuoteTask = quoteTasks.SingleOrDefault(qt => qt.TaskCD == task.TaskCD);
			task.Type = relatedQuoteTask?.Type ?? ProjectTaskType.CostRevenue;
		}
	}
}
