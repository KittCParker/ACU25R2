using PX.Objects.PJ.DrawingLogs.Descriptor;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Data;
using PX.Objects.CN.Common.Services.DataProviders;
using PX.Objects.CR.Extensions;
using PX.Objects.PJ.DrawingLogs.PJ.Graphs;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class DrawingLogEntry_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<DrawingLogEntry_ActivityDetailsExt, DrawingLogEntry, DrawingLog, DrawingLog.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class DrawingLogEntry_ActivityDetailsExt : ProjectManagementActivityDetailsExt<DrawingLogEntry, DrawingLog, DrawingLog.noteID>
	{
		[InjectDependency]
		public IProjectDataProvider ProjectDataProvider
		{
			get;
			set;
		}

		public virtual void _(Events.RowSelected<DrawingLog> args)
		{
			SetActivityDefaultSubject();
		}

		private void SetActivityDefaultSubject()
		{
			var drawingLog = Base.DrawingLog.Current;

			if (drawingLog.ProjectId != null)
			{
				var projectCd = ProjectDataProvider.GetProject(Base, drawingLog.ProjectId).ContractCD;
				SetActivityDefaultSubject(DrawingLogMessages.DrawingLogEmailDefaultSubject,
					drawingLog.DrawingLogCd, projectCd, drawingLog.Title);
			}
		}
	}
}
