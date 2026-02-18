using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PJ.ProjectsIssue.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.Graphs;

namespace PX.Objects.PJ.PhotoLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ProjectIssueMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<ProjectIssueMaint_ActivityDetailsExt, ProjectIssueMaint, ProjectIssue, ProjectIssue.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ProjectIssueMaint_ActivityDetailsExt : ProjectManagementActivityDetailsExt<ProjectIssueMaint, ProjectIssue, ProjectIssue.noteID>
	{
		public override void Initialize()
		{
			base.Initialize();

			PXUIFieldAttribute.SetVisible<CRPMTimeActivity.categoryID>(this.Activities.Cache, null, false);
		}
	}
}
